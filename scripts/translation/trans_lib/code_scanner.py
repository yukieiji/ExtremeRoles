"""C# ソースコード内の Tr.GetString 呼び出しと enum 定義をスキャンするモジュール。"""

from collections.abc import Sequence
from dataclasses import dataclass
from pathlib import Path
import re

from trans_lib.resx import clean_translation_key
from trans_lib.role_parser import strip_cs_comments

DEFAULT_CODE_SEARCH_DIRS: tuple[Path, ...] = (Path("ExtremeRoles"),)

_ENUM_DEF_RE = re.compile(
    r"(?:public|internal|private|protected)?\s*enum\s+([A-Za-z_]\w*)(?:\s*:\s*\w+)?\s*\{([^}]+)\}",
    re.DOTALL,
)
_TR_STRING_RE = re.compile(
    r'Tr\.GetString\s*\(\s*"((?:\\.|[^"\\])*)"\s*(?:,|\))',
    re.MULTILINE,
)
_TR_ENUM_RE = re.compile(
    r"Tr\.GetString\s*\(\s*([A-Z][A-Za-z0-9_]*)\.([A-Z][A-Za-z0-9_]*)(?:\.ToString\(\))?\s*(?:,|\))",
    re.MULTILINE,
)


@dataclass(frozen=True)
class TrStringCall:
    """Tr.GetString("...") 呼び出しの情報。"""

    file_path: str
    line: int
    raw_key: str
    cleaned_key: str


@dataclass(frozen=True)
class TrEnumCall:
    """Tr.GetString(Enum.Value) 呼び出しの情報。"""

    file_path: str
    line: int
    enum_name: str
    value_name: str


@dataclass(frozen=True)
class TrScanResult:
    """Tr.GetString 呼び出しスキャン結果。"""

    string_calls: list[TrStringCall]
    enum_calls: list[TrEnumCall]


def collect_project_enums(
    search_dirs: Sequence[Path] | None = None,
) -> dict[str, set[str]]:
    """指定ディレクトリ配下の C# ファイルから enum 定義を収集します。"""
    dirs = search_dirs if search_dirs is not None else DEFAULT_CODE_SEARCH_DIRS
    enums: dict[str, set[str]] = {}

    for search_dir in dirs:
        if not search_dir.exists():
            continue
        for file_path in sorted(search_dir.rglob("*.cs")):
            content = strip_cs_comments(
                file_path.read_text(encoding="utf-8", errors="ignore")
            )
            for match in _ENUM_DEF_RE.finditer(content):
                enum_name = match.group(1)
                members = enums.setdefault(enum_name, set())
                for raw_entry in match.group(2).split(","):
                    entry = raw_entry.strip()
                    if not entry:
                        continue
                    member_name = entry.split("=")[0].strip()
                    if re.fullmatch(r"[A-Za-z_]\w*", member_name):
                        members.add(member_name)

    return enums


def scan_tr_get_string_calls(
    search_dirs: Sequence[Path] | None = None,
    project_enums: dict[str, set[str]] | None = None,
) -> TrScanResult:
    """C# ソース内の Tr.GetString("{文字列}") と Tr.GetString(Enum.Value) を抽出します。"""
    dirs = search_dirs if search_dirs is not None else DEFAULT_CODE_SEARCH_DIRS
    enums = (
        project_enums
        if project_enums is not None
        else collect_project_enums(dirs)
    )

    string_calls: list[TrStringCall] = []
    enum_calls: list[TrEnumCall] = []

    for search_dir in dirs:
        if not search_dir.exists():
            continue
        for file_path in sorted(search_dir.rglob("*.cs")):
            cleaned_content = strip_cs_comments(
                file_path.read_text(encoding="utf-8", errors="ignore")
            )

            for match in _TR_STRING_RE.finditer(cleaned_content):
                raw_key = match.group(1)
                cleaned_key = clean_translation_key(raw_key)
                line = cleaned_content.count("\n", 0, match.start()) + 1
                string_calls.append(
                    TrStringCall(
                        file_path=str(file_path),
                        line=line,
                        raw_key=raw_key,
                        cleaned_key=cleaned_key,
                    )
                )

            for match in _TR_ENUM_RE.finditer(cleaned_content):
                enum_name = match.group(1)
                value_name = match.group(2)
                if enum_name not in enums or value_name not in enums[enum_name]:
                    continue
                line = cleaned_content.count("\n", 0, match.start()) + 1
                enum_calls.append(
                    TrEnumCall(
                        file_path=str(file_path),
                        line=line,
                        enum_name=enum_name,
                        value_name=value_name,
                    )
                )

    return TrScanResult(string_calls=string_calls, enum_calls=enum_calls)
