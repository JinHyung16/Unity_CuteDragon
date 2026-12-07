#!/bin/sh
# xlsx 를 CSV 로 펴서 git 이 텍스트 diff 를 낼 수 있게 한다. (diff.xlsx.textconv)
#
# 두 가지를 처리한다:
#  1) xlsx2csv 실행 파일이 PATH 에 없어도 되게 python -m 으로 부른다 — GUI 클라이언트는
#     사용자 PATH 를 그대로 물려받지 않아서 'command not found' 가 난다.
#     python 경로는 GIT_XLSX_PYTHON 으로 바꿀 수 있다.
#  2) 이 저장소의 xlsx 는 Git LFS 라 커밋된 블롭이 '포인터 텍스트'다. 그대로 변환기에
#     넘기면 zip 이 아니라서 실패하므로, 포인터면 smudge 로 실물을 복원해 변환한다.
#  3) Windows python 은 stdout 을 cp949 로 쓴다 — 시트에 한글이나 '—' 가 있으면
#     UnicodeEncodeError 로 죽는다. UTF-8 을 강제한다.

PYTHONIOENCODING=utf-8
PYTHONUTF8=1
export PYTHONIOENCODING PYTHONUTF8

# python 해석 순서: 명시 지정 > py 런처(Windows 시스템 PATH 라 GUI 에서도 잡힌다) > python3 > python
if [ -n "$GIT_XLSX_PYTHON" ]; then
    PYTHON="$GIT_XLSX_PYTHON"
elif command -v py >/dev/null 2>&1; then
    PYTHON="py -3"
elif command -v python3 >/dev/null 2>&1; then
    PYTHON="python3"
else
    PYTHON="python"
fi

SRC="$1"

if head -c 64 "$SRC" 2>/dev/null | grep -q 'git-lfs'; then
    TMP="$(mktemp -t xlsxtextconv.XXXXXX)"
    trap 'rm -f "$TMP"' EXIT
    git lfs smudge < "$SRC" > "$TMP"
    SRC="$TMP"
fi

exec $PYTHON -m xlsx2csv -a -d '|' "$SRC"
