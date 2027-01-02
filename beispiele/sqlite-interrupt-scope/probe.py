"""SQLite interrupt scope and transaction state using synthetic in-memory data."""
import sqlite3
import sys
import threading

NUM = ('WITH RECURSIVE n(i) AS (VALUES(1) UNION ALL SELECT i+1 FROM n '
       'WHERE i<100) SELECT i FROM n')

def expect_interrupt(action):
    try:
        action()
    except sqlite3.Error as exc:
        assert exc.sqlite_errorcode == sqlite3.SQLITE_INTERRUPT
    else:
        raise AssertionError('Expected SQLITE_INTERRUPT')


def main():
    db = sqlite3.connect(':memory:', isolation_level=None)
    other = sqlite3.connect(':memory:', isolation_level=None)
    try:
        print(f'SQLite {sqlite3.sqlite_version}', file=sys.stderr)
        db.interrupt()
        assert db.execute('SELECT 100').fetchone() == (100,)
        print('idle: next=100')
        a = db.execute(NUM)
        try:
            assert a.fetchone() == (1,)
            db.interrupt()
            assert other.execute('SELECT 42').fetchone() == (42,)
            expect_interrupt(lambda: db.execute(NUM).fetchone())
            expect_interrupt(a.fetchone)
        finally:
            a.close()
        assert db.execute('SELECT 42').fetchone() == (42,)
        print('active: first=1 other=42 new=9 original=9 after=42')
        db.execute('CREATE TABLE t(x INTEGER)')
        db.execute('BEGIN')
        db.execute('INSERT INTO t VALUES(7)')
        a = db.execute(NUM)
        try:
            assert a.fetchone() == (1,)
            db.interrupt()
            expect_interrupt(a.fetchone)
            assert db.in_transaction
        finally:
            a.close()
        db.execute('COMMIT')
        assert db.execute('SELECT x FROM t').fetchall() == [(7,)]
        print('select: interrupted=9 transaction=active committed=7')
        db.execute('BEGIN')
        db.execute('INSERT INTO t VALUES(8)')
        calls = []

        def stop_at(i):
            calls.append(i)
            if i == 2:
                # The connection stays alive; the other thread only calls interrupt.
                t = threading.Thread(target=db.interrupt)
                t.start()
                t.join()
            return i

        db.create_function('stop_at', 1, stop_at)
        expect_interrupt(lambda: db.execute('INSERT INTO t ' + NUM.replace('SELECT i FROM n', 'SELECT stop_at(i) FROM n')))
        assert not db.in_transaction and calls == [1, 2]
        assert db.execute('SELECT x FROM t').fetchall() == [(7,)]
        print('dml: interrupted=9 callbacks=1,2 transaction=rolled-back remaining=7')
    finally:
        other.close()
        db.close()


if __name__ == '__main__':
    main()
