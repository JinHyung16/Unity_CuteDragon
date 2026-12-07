# _DataExporter — 무엇을 누르나

**직접 누르는 것은 셋뿐이다.** 나머지 bat 은 유니티나 클론 시 한 번만 도는 뒤판이라
평소에 열 일이 없다.

## 기획이 누른다

| 파일 | 언제 | 무엇이 되나 |
|---|---|---|
| **`데이터_내보내기.bat`** | 게임 엑셀을 고쳤을 때마다 | 엑셀 → `Assets/GameData/*.json` · 끝에 미사용 JSON 자동 정리 |
| **`번역_내보내기.bat`** | 번역 시트를 고쳤을 때마다 | 시트 최신화(`sync`) → `Assets/GameData/Localization/*.json` + `LocalKey.cs` |
| `태그_편집기설치.bat` | 클론 후 **한 번** | 액션 스크립트 태그 VSCode 확장 설치 |

둘 다 **그냥 두 번 눌러 실행하면 된다.** `데이터_내보내기.bat` 은 인자가 없으면 전수(=전부 다시 쓴다)로 돌고,
그때만 미사용 JSON 정리가 함께 돈다.

⚠ **두 bat 은 서로 부르지 않는다.** `번역_내보내기.bat` 의 `sync` 는 디스크에 있는 `Assets/GameData/*.json` 을
읽으므로, 게임 엑셀에서 번역 대상 문구를 고쳤으면 **`데이터_내보내기.bat` 을 먼저** 누른 뒤 번역을 누른다.

⚠ **파일 하나만 지정하는 것은 지금 안 걸린다** (`데이터_내보내기.bat Xxx.xlsx`).
bat 95줄의 `echo %~1 | findstr "\.xlsx$"` 가 `echo` 가 붙이는 꼬리 공백 때문에 `$` 앵커에 안 맞아
**항상 전수로 떨어진다.** 전수가 안전한 쪽이라(폴더 트리 표는 부분 내보내기가 행을 잃는다) 그대로 뒀다.

## 사람이 직접 안 누른다 (뒤판)

| 파일 | 누가 부르나 | 무엇 |
|---|---|---|
| `내부/코드생성.bat` | **유니티가 부른다** — `Tools/GameData/Generate Code` (Ctrl+G) | 엑셀 → `DataLoader/Generated/*.cs` |
| `내부/링크만들기.bat` | 클론 후 한 번 (개발) | `ActionScript/Design` ↔ `Assets/Resources/ActionScripts` 정션 링크 |
| `내부/태그문서생성.bat` | 태그 어휘가 바뀔 때 (개발) | 액션 스크립트 태그 문서 생성 |

⚠ **`내부/코드생성.bat` 을 손으로 누를 일은 없다.** 유니티에서 `Ctrl+G` 가 이걸 부른다
(`DataLoader/Editor/DataSourceMenu.cs`). C# 은 개발이 올리는 것이라 기획 손이 닿지 않는다.

## 번역은 따로 누른다

`번역_내보내기.bat` 이 **`translation.exe sync` → `export`** 를 돌린다.
`데이터_내보내기.bat` 은 번역을 건드리지 않는다 — 두 bat 은 서로 부르지 않는다.

```
_DataExporter/Localization/
    LocalizationData.xlsx      UI·코드 문자열 — 손으로 쓴다
    DB/<표이름>.xlsx            게임 DB 컬럼 — sync 가 게임 JSON 에서 채운다 (표마다 한 장)
                    ↓ export
Assets/GameData/Localization/  Korean.json · English.json · LocalizationManifest.json
```

- **번역가는 `English` 칸만 채운다.** 원문(`Korean`)은 게임 엑셀이 진실 소스라 다음 sync 에서 덮인다 —
  고칠 곳은 `GameData/` 의 엑셀이다.
- 원문이 바뀌면 번역문 앞에 **`[번역수정필요]`** 가 붙는다. 확인하고 지운다.
- 바뀐 것이 없는 시트는 **파일을 아예 안 쓴다.**
- ⚠ `LocalizationData.xlsx` 는 손으로 쓰는 한 장이라 sync 가 건너뛴다 —
  「sourceTable 이 없어 sync 를 건너뜁니다」 **경고 1건이 정상이다.**

시트에 무엇을 적나 · UI 키를 늘리는 법 → 보관함 `skills/데이터/엑셀 시트.md` §7
미리 보기 (시트를 안 건드린다):

```bash
Translation/bin/publish/translation.exe sync -c Translation/translation.config.json --dry-run
```

## 두 갈래는 산출물이 다르다

```
기획  엑셀 → 데이터_내보내기.bat                → JSON  (Assets/GameData/)        ← 기획이 커밋
개발  엑셀 → 유니티 Ctrl+G (내부/코드생성.bat)  → C#    (DataLoader/Generated/)   ← 개발이 커밋
```

`데이터_내보내기.bat` 은 **C# 을 만들지 않는다.** 컬럼을 늘렸거나 시트를 새로 만들었으면
개발에게 `Ctrl+G` 를 눌러 달라고 한다.

## 미사용 정리 — 누른 쪽이 자기 몫을 치운다

**따로 부를 것이 없다.** 늘 누르던 것을 누르면 그쪽이 정리된다.

| 누른 것 | 치우는 것 |
|---|---|
| `데이터_내보내기.bat` (전수) | 미사용 **JSON** — 엑셀에 그 이름의 출력이 없는 것 |
| `번역_내보내기.bat` | 치우지 않는다 — 번들과 `LocalKey.cs` 를 매번 다시 쓴다 |
| 유니티 `Ctrl+G` | 미사용 **생성 C#** — 시트가 없어진 데이터 클래스 |

규칙과 손으로 확인하는 법 → **[내부/게이트/README.md](내부/게이트/README.md)**

## 더 볼 곳

| 하려는 것 | 어디 |
|---|---|
| 적 등장·발사 순서를 짠다 | [ActionScript/README.md](ActionScript/README.md) |
| DB 이름 규약을 전수로 잰다 | [내부/게이트/README.md](내부/게이트/README.md) |
| 시트 서식 · 컬럼 규약 | 보관함 `skills/데이터/엑셀 시트.md` |

## 데이터 소스: Drive 스프레드시트

본 DB 는 Drive 스프레드시트이고 로컬 엑셀은 없다. 유니티 `Tools/GameData/Generate Code`(Ctrl+G)가 Drive 에서 `GameData`, `Localization` 폴더를 `Library/GameData_Sheet`, `Library/Localization_Sheet` 로 받아 JSON, C#, 번역 번들을 만든다. 번역 sync 가 새 글자 행을 채우면 바뀐 시트만 Drive 로 되돌려 올린다.

- 설정은 `Tools/GameData/Google Sheet Settings`. Drive 루트 폴더 URL, Client ID, Client Secret 을 넣고 인증한다. Secret 은 그 PC 에디터 설정에만 둔다.
- Drive 의 폴더 구조와 파일 이름은 바꾸지 않는다. 행의 `FilePath` 가 이 경로에서 나온다.
- 두 bat 과 `내부/게이트` 검사 스크립트의 기본 입력도 `Library` 의 받은 사본이다. Ctrl+G 로 받아 둔 뒤에 쓴다.
