// Synthetische Alarmprüfung: 2 Ziehungen ohne Zurücklegen pro Schicht.
// node beispiele/ml-audit-stichprobe/stratified.mjs
const alarm = [1, 1, 1, 0];
const silent = [1, 1, ...Array(18).fill(0)];
function pairCounts(values) {
  const sums = [];
  for (let i=0; i<values.length; i++)
    for (let j=i+1; j<values.length; j++)
      sums.push(values[i]+values[j]);
  return sums;
}
function measure(weighted = true) {
  let n=0, flat=0, ht=0, noSilentPositive=0, min=Infinity, max=-Infinity;
  for (const a of pairCounts(alarm)) for (const s of pairCounts(silent)) {
    n++;
    flat += (a+s)/4;
    const estimate = weighted ? (a*2+s*10)/24 : (a+s)/4;
    ht += estimate;
    if (s===0) noSilentPositive++;
    min=Math.min(min,estimate);
    max=Math.max(max,estimate);
  }
  return {draws:n, truth:5/24, naive:flat/n, ht:ht/n, noSilentPositive, min,max};
}
function assertDesign(r) {
  if (r.draws!==1140 || Math.abs(r.ht-r.truth)>1e-12 ||
      Math.abs(r.naive-.425)>1e-12 || r.noSilentPositive!==918 ||
      r.min!==2/24 || r.max!==24/24) throw new Error("design oracle");
}
const result=measure();
assertDesign(result);
let controlFailed=false;
try { assertDesign(measure(false)); } catch (e) {
  if (e.message!=="design oracle") throw e;
  controlFailed=true;
}
if (!controlFailed) throw new Error("negative control did not fail");
console.log(JSON.stringify({result,controlFailed}));
