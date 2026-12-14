"""役職翻訳キーの生成および .resx ファイルの読み書き・検証ロジック。"""

from dataclasses import dataclass, field
from pathlib import Path
import re
from typing import cast
from lxml import etree as ET

RESX_DIR = Path("ExtremeRoles/Translation/resx")
MISSING_VALUE_MARKER = "STRMISS"
IGNORED_TRANSLATION_KEYS: frozenset[str] = frozenset(
    {
        "InvestigatorApprenticeIntroDescription",
        "YardbirdIntroDescription",
        "SidekickIntroDescription",
        "ServantIntroDescription",
        "DollIntroDescription",
        "LawbreakerIntroDescription",
        "ChimeraIntroDescription",
        "IronMateIntroDescription",
        "langTranslate",
        "translatorMember",
    }
)
_XML_NAMESPACE = "http://www.w3.org/XML/1998/namespace"
_KEY_CLEANER_RE = re.compile(r"(<.*?>)|(^-\s*)")
_IGNORE_TRANS_KEY_RE = re.compile(r"\|.*?\|")


@dataclass
class ResxEmptyEntry:
    """値が空白または STRMISS の .resx エントリー。"""

    resx_name: str
    key: str
    value: str


@dataclass
class ResxDuplicateValueGroup:
    """同じ翻訳値を持つ .resx エントリー群。"""

    value: str
    entries: list[tuple[str, str]] = field(default_factory=list)


@dataclass
class ResxDuplicateKeyGroup:
    """複数の .resx に重複定義されているキー。"""

    key: str
    resx_names: list[str] = field(default_factory=list)


@dataclass
class ResxValueIssues:
    """ベース .resx 群内の空白・重複値・重複キーの検出結果。"""

    empty_entries: list[ResxEmptyEntry] = field(default_factory=list)
    duplicate_values: list[ResxDuplicateValueGroup] = field(default_factory=list)
    duplicate_keys: list[ResxDuplicateKeyGroup] = field(default_factory=list)


def clean_translation_key(raw_key: str) -> str:
    """TranslationControllerExtension.clean と同等のキー正規化を行います。"""
    cleaned = _IGNORE_TRANS_KEY_RE.sub("", raw_key)
    cleaned = _KEY_CLEANER_RE.sub("", cleaned)
    return cleaned.strip()


def generate_translation_keys(
    option_name_prefix: str, option_names: set[str]
) -> list[str]:
    """ロールの標準的な翻訳キーのリストを生成します。"""
    keys = [
        option_name_prefix,
        f"{option_name_prefix}FullDescription",
        f"{option_name_prefix}ShortDescription",
        f"{option_name_prefix}IntroDescription",
    ]
    for option in sorted(option_names):
        keys.append(f"{option_name_prefix}{option}")
    return keys


def build_expected_role_keys(
    role_name: str, team_name: str, option_names: set[str]
) -> list[str]:
    """チーム種別を考慮して役職に期待される翻訳キー一覧を生成します。"""
    keys = generate_translation_keys(role_name, option_names)
    if "Ghost" in team_name or role_name == "Wisp":
        intro_key = f"{role_name}IntroDescription"
        if intro_key in keys:
            keys.remove(intro_key)
    return keys


def load_resx_entries(file_path: str | Path) -> dict[str, str]:
    """単一の .resx ファイルから {key: value} マップを読み込みます。"""
    path = Path(file_path)
    if not path.exists():
        return {}

    try:
        with open(path, "rb") as f:
            parser = ET.XMLParser(recover=True)
            tree = ET.parse(f, parser)
            root = tree.getroot()
    except (OSError, ET.XMLSyntaxError):
        return {}

    if root is None:
        return {}

    entries: dict[str, str] = {}
    data_nodes = cast(list[ET.ElementBase], root.xpath("//data[@name]"))
    for data in data_nodes:
        key = data.get("name")
        if not key:
            continue
        value_element = data.find("value")
        text = (
            value_element.text
            if value_element is not None and value_element.text is not None
            else ""
        )
        entries[key] = text
    return entries


def load_all_base_resx_entries(
    resx_dir: str | Path = RESX_DIR,
) -> dict[str, dict[str, str]]:
    """指定ディレクトリ配下のベース .resx ファイル（言語サフィックスなし）をすべて読み込みます。"""
    target_dir = Path(resx_dir)
    if not target_dir.exists():
        return {}

    result: dict[str, dict[str, str]] = {}
    for resx_path in sorted(target_dir.glob("*.resx")):
        if len(resx_path.name.split(".")) != 2:
            continue
        result[resx_path.stem] = load_resx_entries(resx_path)
    return result


def find_resx_issues(all_resx: dict[str, dict[str, str]]) -> ResxValueIssues:
    """ベース .resx 群から空白値・同じ値・重複キーを検出します。"""
    key_locations: dict[str, list[str]] = {}
    value_locations: dict[str, list[tuple[str, str]]] = {}
    empty_entries: list[ResxEmptyEntry] = []

    for resx_name, entries in sorted(all_resx.items()):
        for key, value in entries.items():
            key_locations.setdefault(key, []).append(resx_name)
            if key in IGNORED_TRANSLATION_KEYS:
                continue
            stripped = value.strip()
            if stripped == "" or stripped == MISSING_VALUE_MARKER:
                empty_entries.append(
                    ResxEmptyEntry(resx_name=resx_name, key=key, value=stripped)
                )
            else:
                value_locations.setdefault(stripped, []).append((resx_name, key))

    duplicate_keys = [
        ResxDuplicateKeyGroup(key=key, resx_names=names)
        for key, names in sorted(key_locations.items())
        if len(names) > 1
    ]
    duplicate_values = [
        ResxDuplicateValueGroup(value=val, entries=items)
        for val, items in value_locations.items()
        if len(items) > 1
    ]

    return ResxValueIssues(
        empty_entries=empty_entries,
        duplicate_values=duplicate_values,
        duplicate_keys=duplicate_keys,
    )


def update_resx_file(file_path: str, keys_to_add: list[str]) -> int:
    """lxml を使用して、新しい翻訳キーを .resx ファイルに追加します。"""
    try:
        with open(file_path, "rb") as f:
            parser = ET.XMLParser(recover=True)
            tree = ET.parse(f, parser)
            root = tree.getroot()
    except (IOError, ET.XMLSyntaxError):
        root = ET.Element("root")
        tree = ET.ElementTree(root)

    data_nodes = cast(list[ET.ElementBase], root.xpath("//data[@name]"))
    existing_keys = {data.get("name") for data in data_nodes}

    added_count = 0
    for key in keys_to_add:
        if key not in existing_keys:
            data_element = ET.SubElement(root, "data")
            data_element.set("name", key)
            data_element.set(f"{{{_XML_NAMESPACE}}}space", "preserve")
            value_element = ET.SubElement(data_element, "value")
            value_element.text = MISSING_VALUE_MARKER
            print(f"  新しいキーを追加中: {key}")
            added_count += 1

    if added_count > 0:
        ET.indent(root, space="  ")
        with open(file_path, "wb") as f:
            tree.write(f, pretty_print=True, xml_declaration=True, encoding="utf-8")

    return added_count
