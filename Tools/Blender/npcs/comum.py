# -*- coding: utf-8 -*-
import sys, traceback
ARGS = sys.argv[sys.argv.index("--") + 1:]
LOG = ARGS[0]
LINES = []
def out(*a):
    t = " ".join(str(x) for x in a)
    print(t); LINES.append(t)
def run(main):
    try:
        main()
    except Exception:
        out(traceback.format_exc())
    open(LOG, "w", encoding="utf-8").write("\n".join(LINES))
    open(LOG + ".fim", "w").write("ok")
