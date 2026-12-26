import concurrent.futures as cf
import json, os, time, urllib.request, threading, traceback
from pathlib import Path
PORT=11445
MODEL='qwen2.5:14b-instruct-q3_K_M'
URL=f'http://127.0.0.1:{PORT}'
SCHEMA={'type':'object','properties':{'answer':{'type':'string'}},'required':['answer'],'additionalProperties':False}
OPTIONS={'temperature':0,'seed':42,'num_ctx':1024,'num_predict':64,'num_thread':4}

def unique_pairs(pairs):
    out={}
    for key,val in pairs:
        if key in out: raise ValueError('duplicate key')
        out[key]=val
    return out

def chat(name,prompt,expected,origin):
    start=time.monotonic(); first=None; chunks=[]; final={}; error=None
    payload={'model':MODEL,'messages':[{'role':'system','content':'Answer the user from the supplied synthetic data only. Return exactly one JSON object with a string field answer. No extra fields.'},{'role':'user','content':prompt}], 'format':SCHEMA,'stream':True,'keep_alive':'10m','options':OPTIONS}
    try:
        req=urllib.request.Request(URL+'/api/chat',data=json.dumps(payload).encode(),headers={'Content-Type':'application/json'})
        # Loopback only; disable any inherited proxies.
        opener=urllib.request.build_opener(urllib.request.ProxyHandler({}))
        with opener.open(req,timeout=180) as resp:
            for raw in resp:
                x=json.loads(raw); content=x.get('message',{}).get('content','')
                if 'error' in x: raise RuntimeError(x['error'])
                if content:
                    if first is None: first=time.monotonic()
                    chunks.append(content)
                if x.get('done'):
                    final=x; break
        ans=json.loads(''.join(chunks),object_pairs_hook=unique_pairs)
        valid=final.get('done') is True and final.get('done_reason')=='stop' and type(ans) is dict and ans=={'answer':expected}
    except Exception as e:
        error=f'{type(e).__name__}: {e}'; valid=False; ans=None
    end=time.monotonic()
    return {'name':name,'request_started_ms':round((start-origin)*1000,3),'first_visible_content_ms':None if first is None else round((first-origin)*1000,3),'elapsed_ms':round((end-start)*1000,3),'response_finished_ms':round((end-origin)*1000,3),'finish_reason':final.get('done_reason'),'expected':expected,'answer':ans,'raw_text':''.join(chunks),'quality_pass':valid,'error':error,'provider_metrics':{k:final.get(k) for k in ['total_duration','load_duration','prompt_eval_count','prompt_eval_duration','eval_count','eval_duration']}}

FIXTURES=[('CERULEAN-37','MAGENTA-99','KIWI-52','MAPLE-24'),('COBALT-61','AMBER-17','LIME-43','CEDAR-82')]

def run_pair(rep,topology,mode):
    a,b,c,d=FIXTURES[rep]
    facts=f'Fictional registry (only authoritative source): card A has identifier {a}; card B has identifier {b}; code {a} maps to destination {c}; code {b} maps to destination {d}. '
    prompt_a=facts+'Return the identifier for card A.'
    prompt_b=facts+'Return the identifier for card B.'
    start=time.monotonic(); calls=[]
    def short():
        time.sleep(0.25)
        return chat('short_chat','The exact status string is READY. Return that string.', 'READY',start)
    with cf.ThreadPoolExecutor(max_workers=3) as pool:
        sc=pool.submit(short)
        if topology=='independent' and mode=='parallel2':
            fa=pool.submit(chat,'A',prompt_a,a,start); fb=pool.submit(chat,'B',prompt_b,b,start)
            calls.extend([fa.result(),fb.result()])
        else:
            r=chat('A',prompt_a,a,start); calls.append(r)
            if topology=='independent': calls.append(chat('B',prompt_b,b,start))
            elif r['quality_pass']:
                # Dependency is real: B is not prepared from oracle; use accepted A output.
                identifier=r['answer']['answer']
                calls.append(chat('B',facts+f'Return the destination mapped to the accepted identifier {identifier}.',c,start))
        calls.append(sc.result())
    accepted=all(x['quality_pass'] for x in calls if x['name'] in ('A','B')) and sum(x['name'] in ('A','B') for x in calls)==2
    work=[x for x in calls if x['name'] in ('A','B')]; short_call=calls[-1]
    sums={k:None if any(x['provider_metrics'][k] is None for x in calls) else sum(x['provider_metrics'][k] for x in calls) for k in ('prompt_eval_count','eval_count')}
    return {'rep':rep,'topology':topology,'mode':mode,'work_quality_pass':accepted,'time_to_quality_ms':max(x['response_finished_ms'] for x in work) if accepted else None,'total_wall_ms':max(x['response_finished_ms'] for x in calls),'requests':len(calls),'retries':0,'aggregate_reported_tokens_including_short_chat':sums,'short_chat_ttft_ms':None if short_call['first_visible_content_ms'] is None else round(short_call['first_visible_content_ms']-short_call['request_started_ms'],3),'short_chat_pass':short_call['quality_pass'],'calls':calls}

report={'model':MODEL,'model_weight_sha256':'ab276aaec8a716b37167d63977c10db5e29807e6a2a8b9ebfa3ba8bb20602796','server_version':'0.40.25','options':OPTIONS,'local_only':True,'server_parallel_setting':2,'quality_rule':'Exact unique JSON answer, done=true, done_reason=stop; both work answers required','schedule':'short chat independently submitted 250ms after trial start; independent work serial or both submitted; dependent work starts B only once A validated, in both modes','runs':[]}
start=time.monotonic(); warm=chat('warmup','The exact warmup string is READY. Return that string.','READY',start);report['warmup']=warm;print('warmup',warm,flush=True)
if not warm['quality_pass']:
    Path('report.json').write_text(json.dumps(report,indent=2));raise SystemExit(2)
for rep in range(2):
    for topology in ('independent','dependent'):
        modes=('serial','parallel2') if rep==0 else ('parallel2','serial')
        for mode in modes:
            result=run_pair(rep,topology,mode);report['runs'].append(result)
            Path('report.json').write_text(json.dumps(report,indent=2))
            print('trial',rep,topology,mode,{k:v for k,v in result.items() if k not in ('calls','rep','topology','mode')},flush=True)
            if any(x['error'] for x in result['calls']): raise SystemExit(3)
