import sys

from trans_lib.resx import (
    RESX_DIR,
    build_expected_role_keys,
    generate_translation_keys,
    update_resx_file,
)
from trans_lib.role_parser import (
    ClassParseResult,
    ParsedOptionsData,
    ParsedRoleData,
    find_and_parse_role_in_project,
    get_team_name_from_path,
    parse_class_from_content,
    parse_options_from_class_body,
)

__all__ = [
    "ClassParseResult",
    "ParsedOptionsData",
    "ParsedRoleData",
    "find_and_parse_role_in_project",
    "generate_translation_keys",
    "get_team_name_from_path",
    "main",
    "parse_class_from_content",
    "parse_options_from_class_body",
    "update_resx_file",
]


def main() -> None:
    """スクリプトのメインエントリポイント。

    コマンドライン引数から役職名を受け取り、プロジェクト内を検索して、
    関連する翻訳キーを適切な.resxファイルに追加します。
    """
    if len(sys.argv) != 2:
        print("使い方: python add_role_translation_keys.py <役職名>")
        sys.exit(1)

    role_name = sys.argv[1]
    print(f"プロジェクト全体で役職を検索中: {role_name}...")

    parsed_data = find_and_parse_role_in_project(role_name)

    if not parsed_data:
        print(f"エラー: 役職 '{role_name}' のクラス定義が見つかりませんでした。")
        sys.exit(1)

    print(
        f"役職クラス '{parsed_data.class_name}' をファイル内で発見: {parsed_data.file_path}"
    )
    print(
        f"定義済みのオプション {len(parsed_data.options.defined)}個、実装済みのオプション {len(parsed_data.options.implemented)}個を発見しました。"
    )

    unimplemented = parsed_data.options.defined - parsed_data.options.implemented
    if unimplemented:
        print("\nエラー: 定義と実装の間に矛盾が発見されました。", file=sys.stderr)
        print(
            "以下のオプションはenumで定義されていますが、CreateSpecificOptionで実装されていません:",
            file=sys.stderr,
        )
        for opt in sorted(unimplemented):
            print(f"- {opt}", file=sys.stderr)
        sys.exit(1)

    team_name = get_team_name_from_path(parsed_data.file_path)
    keys = build_expected_role_keys(
        role_name, team_name, parsed_data.options.implemented
    )

    default_resx_path = RESX_DIR / f"{team_name}.resx"
    print(f"対象の翻訳ファイル: {default_resx_path}")

    added_count = update_resx_file(str(default_resx_path), keys)

    if added_count > 0:
        print(
            f"\n{added_count}個の新しい翻訳キーを '{default_resx_path}' に正常に追加しました。"
        )
    else:
        print(
            f"\n追加する新しいキーはありません。'{default_resx_path}' は役職 '{parsed_data.class_name}' に対して既に最新の状態です。"
        )


if __name__ == "__main__":
    main()
