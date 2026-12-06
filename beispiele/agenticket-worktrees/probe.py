from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import json, os, subprocess, tempfile
binary = Path("agenticket").resolve()
with tempfile.TemporaryDirectory() as t:
    env = dict(PATH=os.environ["PATH"], HOME=t, GIT_CONFIG_NOSYSTEM="1", LC_ALL="C")
    base = Path(t)
    main, linked = base/"main", base/"linked"
    def git(cwd, *args):
        return subprocess.run(["git", "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", *args],
                              cwd=cwd, env=env, check=True, capture_output=True, timeout=10)
    git(base, "init", "-q", "-b", "main", str(main))
    git(main, "commit", "-q", "--allow-empty", "-m", "Synthetic baseline")
    git(main, "worktree", "add", "-q", "-b", "second", str(linked))
    def call(cwd, *args, check=True):
        return subprocess.run([str(binary), *args, "--json"], cwd=cwd, env=env,
                              check=check, capture_output=True, text=True, timeout=10)
    prerequisite = json.loads(call(main, "add", "--title", "Prerequisite", "--depends-on", "").stdout)["id"]
    blocked = json.loads(call(linked, "add", "--title", "Dependent", "--depends-on", prerequisite).stdout)["id"]
    with ThreadPoolExecutor(max_workers=2) as pool:
        futures = [pool.submit(call, path, "claim", "--next", "--by", actor, check=False)
                   for path, actor in [(main, "first"), (linked, "second")]]
        contenders = [f.result() for f in futures]
    winners = [json.loads(c.stdout) for c in contenders if c.returncode == 0]
    assert len(winners) == 1, [c.returncode for c in contenders]
    winner = winners[0]
    assert winner["id"] == prerequisite
    assert (main/".tickets"/(blocked+".md")).is_file() and not (linked/".tickets").exists()
    assert call(linked, "claim", blocked, check=False).returncode != 0
    call(linked, "done", prerequisite, "--token", winner["claim_token"])
    sequel = json.loads(call(main, "claim", "--next", "--by", "next").stdout)
    assert sequel["id"] == blocked
    print("Zwei Prozesse in getrennten Worktrees: genau ein Claim; Abhängigkeit bis Abschluss blockiert; danach verfügbar.")
