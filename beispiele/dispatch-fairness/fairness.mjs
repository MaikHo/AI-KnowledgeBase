// node beispiele/dispatch-fairness/fairness.mjs
// Deterministische Simulation, keine Laufzeitmessung.
function simulate(jobs, policy) {
  const waiting = [], started = [];
  let free = 0, streak = 0;
  for (let t = 0; started.length < jobs.length; t++) {
    waiting.push(...jobs.filter(j => j.arrival === t));
    if (t < free || waiting.length === 0) continue;
    const i = waiting.findIndex(j => j.kind === "I");
    const b = waiting.findIndex(j => j.kind === "B");
    const pick = policy === "fifo" || i < 0 || b < 0 ? 0
      : policy === "burst2" && streak >= 2 ? b : i;
    const [job] = waiting.splice(pick, 1);
    started.push({ ...job, start: t, wait: t - job.arrival });
    streak = job.kind === "I" ? Math.min(2, streak + 1) : 0;
    free = t + job.duration;
  }
  return started;
}
const mixed = [
  ...Array.from({ length: 3 }, (_, i) => ({ id: "B" + i, kind: "B", arrival: 0, duration: 1 })),
  ...Array.from({ length: 12 }, (_, i) => ({ id: "I" + i, kind: "I", arrival: i, duration: 1 })),
];
const max = (started, kind) => Math.max(...started.filter(j => j.kind === kind).map(j => j.wait));
const modes = ["fifo", "priority", "burst2"];
const rows = modes.map(policy => {
  const s = simulate(mixed, policy);
  if (new Set(s.map(j => j.id)).size !== mixed.length) throw Error("jobs lost or duplicated");
  return { policy, interaktiv_max: max(s, "I"), hintergrund_max: max(s, "B"),
    hintergrund_starts: s.filter(j => j.kind === "B").map(j => j.start) };
});
const expected = [
  ["fifo", 3, 2, [0, 1, 2]],
  ["priority", 0, 14, [12, 13, 14]],
  ["burst2", 3, 8, [2, 5, 8]],
];
if (JSON.stringify(rows.map(Object.values)) !== JSON.stringify(expected)) throw Error(JSON.stringify(rows));
const blocked = simulate([
  { id: "B0", kind: "B", arrival: 0, duration: 8 },
  { id: "I0", kind: "I", arrival: 1, duration: 1 },
], "burst2");
if (blocked.find(j => j.id === "I0")?.wait !== 7) throw Error("non-preemption");
console.log(JSON.stringify({ mixed: rows, longJobInteractiveWait: max(blocked, "I") }, null, 2));
