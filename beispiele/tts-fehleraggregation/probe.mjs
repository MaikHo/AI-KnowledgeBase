// Synthetische Wortfolgen; keine Audio-, ASR- oder GPU-Inferenz.
// Modelliert nur Levenshtein, Clip-Cap und die RTFx-Aggregation.
function distance(a, b) {
  let prev = Array.from({length: b.length + 1}, (_, j) => j);
  for (let i = 1; i <= a.length; i++) {
    const row = [i];
    for (let j = 1; j <= b.length; j++)
      row[j] = Math.min(row[j - 1] + 1, prev[j] + 1, prev[j - 1] + (a[i - 1] !== b[j - 1]));
    prev = row;
  }
  return prev[b.length];
}
const refs = ["heute mittag", "prüfe morgen bitte erneut"].map(s => s.split(" "));
const rates = predictions => {
  const sums = [0, 0, 0];
  refs.forEach((ref, i) => {
    const errors = distance(ref, predictions[i].split(" "));
    sums[0] += errors;
    sums[1] += Math.min(errors, ref.length);
    sums[2] += ref.length;
  });
  return { uncapped: sums[0] / sums[2], capped: sums[1] / sums[2] };
};
const a = rates(["heute mittag eins zwei drei vier fünf", "prüfe morgen bitte erneut"]);
const b = rates(["heute mittag", "prüfe"]);
const rtfx = (1 + 5) / (0.5 + 1.5);
if (!(a.uncapped > b.uncapped && a.capped < b.capped && rtfx === 3))
  throw new Error("Abweichende Aggregation");
const result = { a, b, rtfx };
if (typeof console !== "undefined") console.log(JSON.stringify(result));
