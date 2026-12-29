"""Actual SQLite FTS5 test using two visible and eight synthetic hidden rows."""
import sqlite3
import unittest
from contextlib import closing

VISIBLE = ((1, "alpha filler"), (2, "beta filler"))
QUERY = "alpha OR beta"


def fixture(hidden_token):
    db = sqlite3.connect(":memory:")
    db.execute("CREATE VIRTUAL TABLE shared USING fts5(body)")
    db.execute("CREATE VIRTUAL TABLE isolated USING fts5(body)")
    db.execute("CREATE TABLE allowed(id INTEGER PRIMARY KEY)")
    db.executemany("INSERT INTO allowed VALUES (?)", ((1,), (2,)))
    db.executemany("INSERT INTO shared(rowid,body) VALUES (?,?)", VISIBLE)
    db.executemany("INSERT INTO isolated(rowid,body) VALUES (?,?)", VISIBLE)
    db.executemany(
        "INSERT INTO shared(rowid,body) VALUES (?,?)",
        ((i, f"{hidden_token} filler") for i in range(3, 11)),
    )
    return db


def shared_ranking(db, *, limit=2):
    # The synthetic host-owned allowlist constrains results before LIMIT.
    return db.execute(
        """SELECT shared.rowid, shared.body, bm25(shared)
           FROM shared JOIN allowed ON allowed.id=shared.rowid
           WHERE shared MATCH ?
           ORDER BY bm25(shared),shared.rowid LIMIT ?""",
        (QUERY, limit),
    ).fetchall()


def isolated_ranking(db):
    return db.execute(
        """SELECT rowid,body,bm25(isolated) FROM isolated
           WHERE isolated MATCH ? ORDER BY bm25(isolated),rowid""",
        (QUERY,),
    ).fetchall()


def ids(rows):
    return [row[0] for row in rows]


class RankingScopeTests(unittest.TestCase):
    def test_allowed_rows_and_bodies_remain_identical(self):
        for hidden in ("alpha", "beta", "gamma"):
            with self.subTest(hidden=hidden), closing(fixture(hidden)) as db:
                self.assertEqual(
                    sorted((i, text) for i, text, _ in shared_ranking(db)),
                    list(VISIBLE),
                )

    def test_hidden_alpha_ranks_beta_first(self):
        with closing(fixture("alpha")) as db:
            rows = shared_ranking(db)
            self.assertEqual(ids(rows), [2, 1])
            self.assertLess(rows[0][2], rows[1][2])

    def test_hidden_beta_ranks_alpha_first(self):
        with closing(fixture("beta")) as db:
            rows = shared_ranking(db)
            self.assertEqual(ids(rows), [1, 2])
            self.assertLess(rows[0][2], rows[1][2])

    def test_neutral_hidden_rows_change_scores_even_without_matching(self):
        with closing(fixture("gamma")) as db:
            shared = shared_ranking(db)
            local = isolated_ranking(db)
            self.assertEqual(ids(shared), ids(local))
            self.assertEqual(shared[0][2], shared[1][2])
            self.assertLess(shared[0][2], local[0][2])

    def test_top_one_without_showing_score_changes(self):
        for hidden, expected in (("alpha", 2), ("beta", 1)):
            with self.subTest(hidden=hidden), closing(fixture(hidden)) as db:
                result = db.execute(
                    """SELECT shared.rowid FROM shared
                       JOIN allowed ON allowed.id=shared.rowid
                       WHERE shared MATCH ?
                       ORDER BY bm25(shared),shared.rowid LIMIT 1""",
                    (QUERY,),
                ).fetchall()
                self.assertEqual(result, [(expected,)])

    def test_isolated_index_has_identical_ranks_and_scores(self):
        with closing(fixture("alpha")) as a, closing(fixture("beta")) as b, closing(fixture("gamma")) as c:
            expected = isolated_ranking(a)
            self.assertEqual(ids(expected), [1, 2])
            self.assertEqual(expected[0][2], expected[1][2])
            self.assertEqual(isolated_ranking(b), expected)
            self.assertEqual(isolated_ranking(c), expected)

    def test_in_place_hidden_update_flips_only_shared_ranking(self):
        with closing(fixture("alpha")) as db:
            before = isolated_ranking(db)
            self.assertEqual(ids(shared_ranking(db)), [2, 1])
            db.execute("UPDATE shared SET body=? WHERE rowid>=3", ("beta filler",))
            db.commit()
            self.assertEqual(ids(shared_ranking(db)), [1, 2])
            self.assertEqual(isolated_ranking(db), before)
            self.assertEqual(
                sorted((i, text) for i, text, _ in shared_ranking(db)),
                list(VISIBLE),
            )

    def test_hiding_rows_is_not_changing_the_index(self):
        with closing(fixture("alpha")) as db:
            self.assertEqual(db.execute("SELECT COUNT(*) FROM shared").fetchone(), (10,))
            self.assertEqual(db.execute("SELECT COUNT(*) FROM allowed").fetchone(), (2,))
            self.assertEqual(db.execute("SELECT COUNT(*) FROM isolated").fetchone(), (2,))
            before = isolated_ranking(db)
            db.execute("DELETE FROM shared WHERE rowid>=3")
            self.assertEqual(shared_ranking(db), before)


if __name__ == "__main__":
    with closing(sqlite3.connect(":memory:")) as db:
        print("SQLite", *db.execute("SELECT sqlite_version(), sqlite_source_id()").fetchone())
    for hidden_token in ("alpha", "beta", "gamma"):
        with closing(fixture(hidden_token)) as db:
            print(hidden_token, "shared", [(i, s) for i, _, s in shared_ranking(db)],
                  "isolated", [(i, s) for i, _, s in isolated_ranking(db)])
    unittest.main()
