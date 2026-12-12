"""プロジェクト全体の翻訳漏れ・空白値・重複値を一括検証する全チェッカー。

使い方:
    uv run scripts/translation/search_lock_translations.py
"""

from dataclasses import dataclass, field
import sys

from trans_lib.code_scanner import (
    TrEnumCall,
    TrStringCall,
    scan_tr_get_string_calls,
)
from trans_lib.resx import (
    MISSING_VALUE_MARKER,
    RESX_DIR,
    ResxValueIssues,
    build_expected_role_keys,
    find_resx_issues,
    load_all_base_resx_entries,
)
from trans_lib.role_parser import (
    collect_role_ids,
    find_and_parse_role_in_project,
    get_team_name_from_path,
)


@dataclass
class RoleCheckResult:
    """単一役職に対する翻訳チェック結果。"""

    role_id: str
    team_name: str
    missing_keys: list[str] = field(default_factory=list)
    empty_or_strmiss_keys: list[str] = field(default_factory=list)
    unimplemented_options: list[str] = field(default_factory=list)
    class_not_found: bool = False
    unknown_team: bool = False

    @property
    def has_issues(self) -> bool:
        """何らかの問題が検出されたかどうかを返します。"""
        return (
            self.class_not_found
            or self.unknown_team
            or bool(self.missing_keys)
            or bool(self.empty_or_strmiss_keys)
            or bool(self.unimplemented_options)
        )


@dataclass
class TrCallIssue:
    """Tr.GetString 呼び出しで検出された翻訳キー問題。"""

    file_path: str
    line: int
    key: str
    label: str


@dataclass
class FullTranslationCheckReport:
    """全チェッカーの集計結果。"""

    checked_role_count: int
    checked_tr_string_count: int
    checked_tr_enum_count: int
    role_results: list[RoleCheckResult] = field(default_factory=list)
    missing_tr_strings: list[TrCallIssue] = field(default_factory=list)
    empty_tr_strings: list[TrCallIssue] = field(default_factory=list)
    missing_tr_enums: list[TrCallIssue] = field(default_factory=list)
    empty_tr_enums: list[TrCallIssue] = field(default_factory=list)
    resx_issues: ResxValueIssues = field(default_factory=ResxValueIssues)

    @property
    def role_issue_results(self) -> list[RoleCheckResult]:
        """問題が検出された役職の結果一覧を返します。"""
        return [result for result in self.role_results if result.has_issues]

    @property
    def has_errors(self) -> bool:
        """翻訳漏れ・空白・重複キーなど修正が必要な問題があるかを返します。"""
        return (
            bool(self.role_issue_results)
            or bool(self.missing_tr_strings)
            or bool(self.empty_tr_strings)
            or bool(self.missing_tr_enums)
            or bool(self.empty_tr_enums)
            or bool(self.resx_issues.empty_entries)
            or bool(self.resx_issues.duplicate_keys)
        )


def _find_key_value(
    key: str,
    team_name: str,
    all_resx: dict[str, dict[str, str]],
    strict_team: bool,
) -> str | None:
    """翻訳キーの値を検索します。見つからない場合は None を返します。"""
    if team_name:
        team_entries = all_resx.get(team_name, {})
        if key in team_entries:
            return team_entries[key]
        if strict_team:
            return None

    for resx_name, entries in all_resx.items():
        if resx_name == team_name:
            continue
        if key in entries:
            return entries[key]

    return None


def _is_empty_or_missing_value(value: str) -> bool:
    stripped = value.strip()
    return stripped == "" or stripped == MISSING_VALUE_MARKER


def check_role_translation(
    role_id: str,
    all_resx: dict[str, dict[str, str]],
    strict_team: bool = False,
) -> RoleCheckResult:
    """指定された 1 役職の翻訳キー漏れ・空値をチェックします。"""
    parsed = find_and_parse_role_in_project(role_id)
    if parsed is None:
        return RoleCheckResult(
            role_id=role_id, team_name="Unknown", class_not_found=True
        )

    team_name = get_team_name_from_path(parsed.file_path)
    if team_name == "Unknown":
        return RoleCheckResult(
            role_id=role_id, team_name=team_name, unknown_team=True
        )

    unimplemented = sorted(parsed.options.defined - parsed.options.implemented)
    expected_keys = build_expected_role_keys(
        role_id, team_name, parsed.options.implemented
    )

    missing_keys: list[str] = []
    empty_or_strmiss_keys: list[str] = []

    for key in expected_keys:
        value = _find_key_value(key, team_name, all_resx, strict_team)
        if value is None:
            missing_keys.append(key)
        elif _is_empty_or_missing_value(value):
            empty_or_strmiss_keys.append(key)

    return RoleCheckResult(
        role_id=role_id,
        team_name=team_name,
        missing_keys=missing_keys,
        empty_or_strmiss_keys=empty_or_strmiss_keys,
        unimplemented_options=unimplemented,
    )


def _check_tr_string_calls(
    calls: list[TrStringCall], all_resx: dict[str, dict[str, str]]
) -> tuple[list[TrCallIssue], list[TrCallIssue]]:
    missing: list[TrCallIssue] = []
    empty: list[TrCallIssue] = []

    for call in calls:
        if not call.cleaned_key:
            continue
        value = _find_key_value(call.cleaned_key, "", all_resx, strict_team=False)
        issue = TrCallIssue(
            file_path=call.file_path,
            line=call.line,
            key=call.cleaned_key,
            label=call.raw_key,
        )
        if value is None:
            missing.append(issue)
        elif _is_empty_or_missing_value(value):
            empty.append(issue)

    return missing, empty


def _check_tr_enum_calls(
    calls: list[TrEnumCall], all_resx: dict[str, dict[str, str]]
) -> tuple[list[TrCallIssue], list[TrCallIssue]]:
    missing: list[TrCallIssue] = []
    empty: list[TrCallIssue] = []

    for call in calls:
        value = _find_key_value(call.value_name, "", all_resx, strict_team=False)
        issue = TrCallIssue(
            file_path=call.file_path,
            line=call.line,
            key=call.value_name,
            label=f"{call.enum_name}.{call.value_name}",
        )
        if value is None:
            missing.append(issue)
        elif _is_empty_or_missing_value(value):
            empty.append(issue)

    return missing, empty


def check_all_translations(strict_team: bool = False) -> FullTranslationCheckReport:
    """役職・Tr.GetString・.resx 空白/重複値の全チェックを実行します。"""
    all_resx = load_all_base_resx_entries(RESX_DIR)
    role_ids = collect_role_ids()
    role_results = [
        check_role_translation(role_id, all_resx, strict_team=strict_team)
        for role_id in role_ids
    ]

    scan_result = scan_tr_get_string_calls()
    missing_tr_strings, empty_tr_strings = _check_tr_string_calls(
        scan_result.string_calls, all_resx
    )
    missing_tr_enums, empty_tr_enums = _check_tr_enum_calls(
        scan_result.enum_calls, all_resx
    )
    resx_issues = find_resx_issues(all_resx)

    return FullTranslationCheckReport(
        checked_role_count=len(role_ids),
        checked_tr_string_count=len(scan_result.string_calls),
        checked_tr_enum_count=len(scan_result.enum_calls),
        role_results=role_results,
        missing_tr_strings=missing_tr_strings,
        empty_tr_strings=empty_tr_strings,
        missing_tr_enums=missing_tr_enums,
        empty_tr_enums=empty_tr_enums,
        resx_issues=resx_issues,
    )


def format_report(report: FullTranslationCheckReport) -> str:
    """全チェッカーの結果を表示用テキストに整形します。"""
    lines: list[str] = []

    lines.append(
        f"=== 役職翻訳チェック ({report.checked_role_count} 件) ==="
    )
    role_issues = report.role_issue_results
    if not role_issues:
        lines.append("  OK: 役職の翻訳キー漏れはありません。")
    else:
        lines.append(f"  NG: {len(role_issues)} 件の役職で問題が見つかりました。")
        for item in role_issues:
            lines.append(f"  [{item.role_id}] ({item.team_name})")
            if item.class_not_found:
                lines.append("    - クラス定義が見つかりません")
                continue
            if item.unknown_team:
                lines.append("    - チーム名をパスから判定できません")
            if item.unimplemented_options:
                lines.append(
                    f"    - 未実装オプション: {', '.join(item.unimplemented_options)}"
                )
            if item.missing_keys:
                lines.append(f"    - 未登録キー: {', '.join(item.missing_keys)}")
            if item.empty_or_strmiss_keys:
                lines.append(
                    f"    - 未翻訳(空/STRMISS): {', '.join(item.empty_or_strmiss_keys)}"
                )

    lines.append(
        f"\n=== Tr.GetString(\"...\") チェック ({report.checked_tr_string_count} 件) ==="
    )
    if not report.missing_tr_strings and not report.empty_tr_strings:
        lines.append("  OK: 未登録・未翻訳のキーはありません。")
    else:
        for issue in report.missing_tr_strings:
            lines.append(
                f"  [未登録] {issue.file_path}:{issue.line} -> \"{issue.key}\""
            )
        for issue in report.empty_tr_strings:
            lines.append(
                f"  [空白/STRMISS] {issue.file_path}:{issue.line} -> \"{issue.key}\""
            )

    lines.append(
        f"\n=== Tr.GetString(Enum.Value) チェック ({report.checked_tr_enum_count} 件) ==="
    )
    if not report.missing_tr_enums and not report.empty_tr_enums:
        lines.append("  OK: 未登録・未翻訳の Enum.Value キーはありません。")
    else:
        for issue in report.missing_tr_enums:
            lines.append(
                f"  [未登録] {issue.file_path}:{issue.line} -> {issue.label} (key: {issue.key})"
            )
        for issue in report.empty_tr_enums:
            lines.append(
                f"  [空白/STRMISS] {issue.file_path}:{issue.line} -> {issue.label} (key: {issue.key})"
            )

    lines.append("\n=== .resx 空白・重複チェック ===")
    if report.resx_issues.duplicate_keys:
        lines.append(
            f"  [重複キー] {len(report.resx_issues.duplicate_keys)} 件:"
        )
        for dup_key in report.resx_issues.duplicate_keys:
            lines.append(
                f"    - {dup_key.key}: {', '.join(dup_key.resx_names)}"
            )

    if report.resx_issues.empty_entries:
        lines.append(
            f"  [空白/STRMISS] {len(report.resx_issues.empty_entries)} 件:"
        )
        for empty in report.resx_issues.empty_entries:
            marker = empty.value if empty.value else "(empty)"
            lines.append(f"    - {empty.resx_name}.{empty.key}: {marker}")
    else:
        lines.append("  OK: 空白/STRMISS のエントリーはありません。")

    if report.resx_issues.duplicate_values:
        lines.append(
            f"  [同じ値(重複値)] {len(report.resx_issues.duplicate_values)} グループ:"
        )
        for group in report.resx_issues.duplicate_values:
            keys_str = ", ".join(f"{r}.{k}" for r, k in group.entries)
            lines.append(f"    - {group.value!r}: {keys_str}")
    else:
        lines.append("  OK: 同じ値を持つキーはありません。")

    return "\n".join(lines)


def main() -> int:
    """全チェッカーを実行し、エラーがあれば 1、なければ 0 を返します。"""
    report = check_all_translations(strict_team=False)
    print(format_report(report))
    return 1 if report.has_errors else 0


if __name__ == "__main__":
    sys.exit(main())
