"""C# 役職クラスとオプション・チーム情報の解析ロジック。"""

from collections.abc import Sequence
from dataclasses import dataclass, field
from pathlib import Path
import re

DEFAULT_ROLE_SEARCH_DIRS: tuple[Path, ...] = (
    Path("ExtremeRoles/Roles"),
    Path("ExtremeRoles/GhostRoles"),
)

_COMMENT_OR_STRING_RE = re.compile(
    r'@"[^"]*(?:""[^"]*)*"|"(?:\\.|[^"\\])*"|//[^\n]*|/\*[\s\S]*?\*/'
)

_ROLE_ENUM_SOURCES: tuple[tuple[Path, str], ...] = (
    (Path("ExtremeRoles/Roles/ExtremeRoleManager.cs"), "ExtremeRoleId"),
    (Path("ExtremeRoles/GhostRoles/ExtremeGhostRoleManager.cs"), "ExtremeGhostRoleId"),
)
_EXCLUDED_ROLE_IDS: frozenset[str] = frozenset({"Null", "VanillaRole"})


@dataclass
class ParsedOptionsData:
    """ロールに定義され、実装されたオプションのセットを保持します。"""

    defined: set[str] = field(default_factory=set)
    implemented: set[str] = field(default_factory=set)


@dataclass
class ClassParseResult:
    """ファイルの内容からクラス定義を解析した結果を保持します。"""

    class_name: str
    class_body: str


@dataclass
class ParsedRoleData:
    """解析されたロールのすべての情報（場所を含む）を保持します。"""

    class_name: str
    file_path: str
    options: ParsedOptionsData


def _replace_comment_preserving_newlines(match: re.Match[str]) -> str:
    text = match.group(0)
    if text.startswith(('"', '@"')):
        return text
    return "".join("\n" if ch == "\n" else " " for ch in text)


def strip_cs_comments(content: str) -> str:
    """C# ソース文字列から行番号を保ったまま行・ブロックコメントを除去します。"""
    return _COMMENT_OR_STRING_RE.sub(_replace_comment_preserving_newlines, content)


def find_and_parse_role_in_project(
    role_name: str,
    search_dirs: Sequence[Path] | None = None,
) -> ParsedRoleData | None:
    """プロジェクト内の C# ファイルをスキャンして、特定のロールクラスを解析します。"""
    dirs = search_dirs if search_dirs is not None else DEFAULT_ROLE_SEARCH_DIRS
    for search_dir in dirs:
        if not search_dir.exists():
            continue
        for file_path in sorted(search_dir.rglob("*.cs")):
            with open(file_path, "r", encoding="utf-8") as f:
                content = f.read()

            class_parse_result = parse_class_from_content(content, role_name)
            if class_parse_result and class_parse_result.class_body:
                options_data = parse_options_from_class_body(
                    class_parse_result.class_body, class_parse_result.class_name
                )
                return ParsedRoleData(
                    class_name=class_parse_result.class_name,
                    file_path=str(file_path),
                    options=options_data,
                )
    return None


def parse_class_from_content(content: str, role_name: str) -> ClassParseResult | None:
    """C# ファイルの内容を解析してクラスを見つけ、その本体を抽出します。"""
    class_match = re.search(
        r"public (?:sealed |abstract )?(?:partial )?class\s+("
        + re.escape(role_name)
        + r"|"
        + re.escape(role_name)
        + r"Role)\b",
        content,
    )
    if not class_match:
        return None

    actual_class_name = class_match.group(1)
    class_start_index = class_match.end()

    try:
        brace_start_index = content.index("{", class_start_index)
    except ValueError:
        return None

    brace_level = 1
    scan_index = brace_start_index + 1
    while scan_index < len(content):
        char = content[scan_index]
        if char == "{":
            brace_level += 1
        elif char == "}":
            brace_level -= 1

        if brace_level == 0:
            class_body_content = content[brace_start_index + 1 : scan_index]
            return ClassParseResult(
                class_name=actual_class_name, class_body=class_body_content
            )

        scan_index += 1

    return None


def parse_options_from_class_body(
    class_body: str, class_name: str
) -> ParsedOptionsData:
    """クラス本体を解析して、定義済みおよび実装済みのオプションを抽出します。"""
    clean_body = strip_cs_comments(class_body)

    defined_options: set[str] = set()
    options_match = re.search(
        r"public enum (?:" + re.escape(class_name) + r"Option|Option)\s*{([^}]+)}",
        clean_body,
        re.DOTALL,
    )
    if options_match:
        options_block = options_match.group(1)
        for raw_entry in options_block.split(","):
            entry = raw_entry.strip()
            if not entry:
                continue
            name = entry.split("=")[0].strip()
            if re.fullmatch(r"[A-Za-z_]\w*", name):
                defined_options.add(name)

    enum_type_pattern = rf"\b(?:{re.escape(class_name)}Option|Option)\.(\w+)\b"
    implemented_options = set(re.findall(enum_type_pattern, clean_body))

    return ParsedOptionsData(defined=defined_options, implemented=implemented_options)


def get_team_name_from_path(file_path: str) -> str:
    """ファイルパスからチーム名を決定します。"""
    path_parts = Path(file_path).parts

    if "Combination" in path_parts:
        return "Combination"

    is_ghost = "GhostRoles" in path_parts
    base_dir = "GhostRoles" if is_ghost else "Roles"

    try:
        base_index = path_parts.index(base_dir)
        check_path = path_parts[base_index + 1]

        if is_ghost:
            return f"Ghost{check_path}"

        if check_path == "Solo":
            team = path_parts[base_index + 2]
            if team in ("Crewmate", "Impostor", "Neutral", "Liberal"):
                return team
    except (ValueError, IndexError):
        return "Unknown"

    return "Unknown"


def collect_role_ids(
    enum_sources: Sequence[tuple[Path, str]] | None = None,
) -> list[str]:
    """ExtremeRoleId / ExtremeGhostRoleId から有効な役職 ID 一覧を収集します。"""
    sources = enum_sources if enum_sources is not None else _ROLE_ENUM_SOURCES
    role_ids: list[str] = []
    seen: set[str] = set()

    for file_path, enum_name in sources:
        if not file_path.exists():
            continue
        content = strip_cs_comments(file_path.read_text(encoding="utf-8"))
        match = re.search(
            rf"public enum {re.escape(enum_name)}\s*:\s*\w+\s*\{{([^}}]+)\}}",
            content,
            re.DOTALL,
        )
        if not match:
            continue

        for raw_entry in match.group(1).split(","):
            entry = raw_entry.strip()
            if not entry:
                continue
            role_id = entry.split("=")[0].strip()
            if not role_id or role_id in _EXCLUDED_ROLE_IDS or role_id in seen:
                continue
            seen.add(role_id)
            role_ids.append(role_id)

    return role_ids
