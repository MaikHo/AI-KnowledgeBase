function choose(n, k) {
  if (k < 0 || k > n) return 0n;
  k = Math.min(k, n-k);
  let result = 1n;
  for (let i=1;i<=k;i++) result = result * BigInt(n-k+i) / BigInt(i);
  return result;
}

// H0: the fixed cohort contains at least "bad" positive silent events.
// With zero findings, reject H0 iff P(X=0 | bad) <= 1/alphaDen.
function meets(n, bad, drawn, alphaDen) {
  return BigInt(alphaDen)*choose(n-bad, drawn) <= choose(n, drawn);
}
function minAudit(n, bad, alphaDen) {
  let lo=0, hi=n;
  while (lo < hi) {
    const mid=Math.floor((lo+hi)/2);
    if (meets(n,bad,mid,alphaDen)) hi=mid; else lo=mid+1;
  }
  return lo;
}
function assert(ok, message) {
  if(!ok) throw new Error(message);
}
// 10 choose 3 equally likely samples; missing two named events gives 8 choose 3.
let samples=0, zeros=0;
for(let a=0;a<10;a++) for(let b=a+1;b<10;b++) for(let c=b+1;c<10;c++) {
  samples++;
  if(a>=2) zeros++;
}
assert(BigInt(samples)===choose(10,3) && BigInt(zeros)===choose(8,3),"exhaustive control");
assert(minAudit(10,1,20)===10,"one silent event forces census on small cohort");
assert(minAudit(10,10,20)===1,"all events positive");
for(const [name,n,bad] of [["known",1000,20],["new",300,6]]) {
  const local=minAudit(n,bad,20);
  const family=minAudit(n,bad,40);
  assert(family>=local && meets(n,bad,family,40) && !meets(n,bad,family-1,40),"cutoff");
  console.log(`${name}: N=${n}, min_fail=${bad}, individual=${local}, simultaneous=${family}`);
}
console.log("PASS exhaustive and boundary controls");
