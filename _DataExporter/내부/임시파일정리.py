import argparse
import os
import sys
import time

IMG = {".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp"}


def target(path):
    ext = os.path.splitext(path)[1].lower()
    return ext in IMG or ext == ".output"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--hours", type=float, default=2.0)
    ap.add_argument("--dry", action="store_true")
    ap.add_argument("--root", default=os.path.join(os.environ.get("LOCALAPPDATA", ""), "Temp", "claude"))
    a = ap.parse_args()

    if not os.path.isdir(a.root):
        print("폴더가 없다:", a.root)
        return 0

    limit = time.time() - a.hours * 3600
    n = size = 0
    for d, _, fs in os.walk(a.root):
        for f in fs:
            p = os.path.join(d, f)
            if not target(p):
                continue
            try:
                st = os.stat(p)
                if st.st_mtime > limit:
                    continue
                if not a.dry:
                    os.remove(p)
                n += 1
                size += st.st_size
            except OSError:
                pass

    if not a.dry:
        for d, _, _ in os.walk(a.root, topdown=False):
            if d != a.root:
                try:
                    os.rmdir(d)
                except OSError:
                    pass

    print(("지울 것" if a.dry else "지움"), f"{n}개, {size / 1048576:.1f} MB (그림과 .output, {a.hours}시간보다 오래된 것)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
