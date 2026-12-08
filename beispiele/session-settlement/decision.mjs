// Synthetisches Zustandsmodell, kein OpenCode-Lauf.
const cases = [
  ["Draining", {owner:true, stopping:false}, "join"],
  ["Stopping", {owner:true, stopping:true}, "wait-and-retry"],
  ["Settling", {owner:false, stopping:false}, "wait-and-retry"],
  ["Idle", null, "start"]
];
const decide = (execution, stable = true) => !execution ? "start"
  : (execution.stopping || (stable && !execution.owner)) ? "wait-and-retry" : "join";
function probe(stable) {
  return cases.map(([phase, state, expected]) => {
    const actual = decide(state, stable);
    return {phase, actual, expected, pass:actual === expected};
  });
}

const before = probe(false);
const after = probe(true);
const repeat = probe(true);
if (before.filter(row => !row.pass).map(row => row.phase).join(",") !== "Settling"
  || after.some(row => !row.pass)
  || JSON.stringify(after) !== JSON.stringify(repeat)) {
  throw new Error("Unerwartete Kontrollentscheidung");
}
console.log(JSON.stringify({before, after}, null, 2));
