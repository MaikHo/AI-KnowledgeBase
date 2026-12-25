import { registerHooks } from 'node:module';
import { existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { mkdir, mkdtemp, writeFile, readFile, rename, rm } from 'node:fs/promises';
import { createHash } from 'node:crypto';
import { execFileSync } from 'node:child_process';
import net from 'node:net';
import assert from 'node:assert/strict';
import path from 'node:path';
registerHooks({resolve(specifier,ctx,next) {
  if(specifier.startsWith('.') && specifier.endsWith('.js') && ctx.parentURL?.startsWith('file:')) {
    const candidate=new URL(specifier.slice(0,-3)+'.ts',ctx.parentURL);
    if(existsSync(fileURLToPath(candidate))) return next(candidate.href,ctx);
  }
  return next(specifier,ctx);
}});
assert.equal(execFileSync('git',['-C','openwiki','rev-parse','HEAD'],{encoding:'utf8'}).trim(),
  '777fd9f70eb0aa11ffaee519167b99a3d2d34419');
let networkAttempts=0;
const originalConnect=net.Socket.prototype.connect;
const originalFetch=globalThis.fetch;
net.Socket.prototype.connect=function(){networkAttempts++;throw Error('No network in the retrieval test');};
globalThis.fetch=async()=>{networkAttempts++;throw Error('No network in the retrieval test');};
const parent=path.resolve('fixtures');
await mkdir(parent,{recursive:true});
const root=await mkdtemp(path.join(parent,'repo-'));
const config=await mkdtemp(path.join(parent,'config-'));
process.env.OPENWIKI_CONFIG_DIR=config;
const git=(...args)=>execFileSync('git',['-C',root,...args],{encoding:'utf8'}).trim();
const digest=s=>'sha256:'+createHash('sha256').update(s).digest('hex');
try{
  const { searchWiki, readWikiSections } = await import('./openwiki/src/retrieval/wiki.ts');
  const { ClaimsStore } = await import('./openwiki/src/claims/brains/code/store.ts');
  await mkdir(path.join(root,'src'),{recursive:true});
  await mkdir(path.join(root,'docs/generated-wiki/architecture'),{recursive:true});
  const old=path.join(root,'src/OldLimit.cs'), current=path.join(root,'src/NewLimit.cs');
  const adr=path.join(root,'docs/ADR-001.md');
  const wiki=path.join(root,'docs/generated-wiki/architecture/limit.md');
  const oldCode='public static class OldLimit { public const int Limit = 10; }\n';
  const newCode='public static class NewLimit { public const int Limit = 12; }\n';
  const human='# Manual ADR\n\nLimit must be explicit, not inferred.\n';
  await writeFile(old,oldCode);
  await writeFile(adr,human);
  await writeFile(path.join(root,'.openwiki.json'),'{"wikiDirectory":"docs/generated-wiki"}\n');
  await writeFile(path.join(root,'docs/generated-wiki/.last-update.json'),'{}\n');
  const body=['---','type: guide','title: Limit contract','description: Synthetic source evidence','sources:','  - id: source','    resource: repo://src/OldLimit.cs#L1-L1','---','','# Limit contract','','## Limit','','OldLimit supports at most ten items.',''].join('\n');
  await writeFile(wiki,body);
  await writeFile(path.join(root,'docs/generated-wiki/quickstart.md'),'# Synthetic quickstart\n');
  // Select the configured custom directory with the actual store factory contract.
  const realStore=new ClaimsStore(root, new (await import('./openwiki/src/repository-wiki/paths.ts')).RepositoryWikiPaths('docs/generated-wiki'));
  const page='/docs/generated-wiki/architecture/limit.md';
  // Paths in actual ClaimsStore are normalized to the configured path.
  await realStore.writePage(page,{schemaVersion:1,pageVersion:await realStore.hashPage(page),claims:[{
    id:'claim-limit',statement:'OldLimit supports at most ten items.',
    evidence:[{resource:'repo://src/OldLimit.cs#L1-L1',version:digest(oldCode)}]}]});
  git('init','-q');git('config','user.email','synthetic@example.invalid');git('config','user.name','Synthetic');
  git('add','.');git('commit','-qm','Initial synthetic source and hand-written wiki fixture');
  const initial=git('rev-parse','HEAD');
  const search1=await searchWiki(root,{query:'OldLimit'});
  assert('results'in search1 && search1.results.length>0);
  const target=search1.results.find(r=>r.ref.some(x=>x.endsWith('limit.md#limit')));
  assert(target,'expected section hit');
  const req={page:'docs/generated-wiki/architecture/limit.md',sections:['limit'],includeProvenance:true};
  const first=await readWikiSections(root,req);
  assert(first.sections[0].content.includes('OldLimit'));
  assert.equal(first.provenance.claims[0].evidence[0].version,digest(oldCode));
  assert.equal(await readFile(old,'utf8'),oldCode);
  assert.equal(await readFile(adr,'utf8'),human);
  await rename(old,current);await writeFile(current,newCode);
  git('add','-A');git('commit','-qm','Rename and change synthetic C# symbol');
  const renamed=git('rev-parse','HEAD');git('merge-base','--is-ancestor',initial,renamed);
  const search2=await searchWiki(root,{query:'OldLimit'});
  assert('results'in search2 && search2.results.some(r=>r.ref.some(x=>x.endsWith('limit.md#limit'))));
  assert.deepEqual(search2,search1);
  const second=await readWikiSections(root,req);
  assert.deepEqual(second,first);
  assert(!existsSync(old));assert.equal(await readFile(current,'utf8'),newCode);
  assert.notEqual(digest(newCode),second.provenance.claims[0].evidence[0].version);
  assert.equal(await readFile(adr,'utf8'),human);
  assert.equal(await readFile(wiki,'utf8'),body);
  assert.equal(git('status','--porcelain'),'');
  console.log('before: wiki hit and source existed, recorded digest matched');
  console.log('after rename: identical wiki hit/read/provenance, old source missing, new digest differs');
  assert.equal(networkAttempts,0);
  console.log('manual ADR and generated fixture unchanged; git status clean; no generate/update, model or instrumented network calls');
}finally{net.Socket.prototype.connect=originalConnect;globalThis.fetch=originalFetch;await rm(root,{recursive:true,force:true});await rm(config,{recursive:true,force:true});}
