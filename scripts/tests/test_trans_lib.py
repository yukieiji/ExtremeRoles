"""trans_lib (role_parser / resx / code_scanner) のユニットテスト。"""

from pathlib import Path

from trans_lib.code_scanner import collect_project_enums, scan_tr_get_string_calls
from trans_lib.resx import (
    build_expected_role_keys,
    clean_translation_key,
    find_resx_issues,
    load_all_base_resx_entries,
    load_resx_entries,
)
from trans_lib.role_parser import (
    collect_role_ids,
    parse_class_from_content,
    parse_options_from_class_body,
    strip_cs_comments,
)


def test_strip_cs_comments_preserves_strings_and_removes_comments() -> None:
    # Arrange
    source = """
    // line comment
    var url = "https://example.com//path";
    var blockInStr = @"/* keep */";
    /* block
       comment */
    var x = 1;
    """

    # Act
    cleaned = strip_cs_comments(source)

    # Assert
    assert "// line comment" not in cleaned
    assert "comment */" not in cleaned
    assert '"https://example.com//path"' in cleaned
    assert '@"/* keep */"' in cleaned
    assert "var x = 1;" in cleaned


def test_parse_class_from_content_supports_partial_class() -> None:
    # Arrange
    content = "public sealed partial class Xion : SingleRoleBase\n{\n    public int Value = 1;\n}"

    # Act
    result = parse_class_from_content(content, "Xion")

    # Assert
    assert result is not None
    assert result.class_name == "Xion"
    assert "public int Value = 1;" in result.class_body


def test_parse_options_ignores_enum_values_and_commented_options() -> None:
    # Arrange
    class_body = """
    public enum SpecialDoveOption
    {
        UseVent = 0,
        TaskCompletedMoney = 10,
    }
    protected override void CreateSpecificOption()
    {
        factory.CreateBoolOption(SpecialDoveOption.UseVent, false);
        /* factory.CreateIntOption(SpecialDoveOption.Unused, 1); */
        // factory.CreateBoolOption(SpecialDoveOption.TaskCompletedMoney, true);
    }
    """

    # Act
    parsed = parse_options_from_class_body(class_body, "SpecialDove")

    # Assert
    assert parsed.defined == {"UseVent", "TaskCompletedMoney"}
    assert parsed.implemented == {"UseVent"}


def test_collect_role_ids_excludes_null_vanilla_and_comments(tmp_path: Path) -> None:
    # Arrange
    manager_file = tmp_path / "ExtremeRoleManager.cs"
    manager_file.write_text(
        """
        public enum ExtremeRoleId : int
        {
            Null = -100,
            VanillaRole = 50,
            // CommentedOutRole,
            Sheriff,
            /* BlockRole, */
            Mayor = 100,
        }
        """,
        encoding="utf-8",
    )
    missing_file = tmp_path / "Missing.cs"

    # Act
    ids = collect_role_ids([(manager_file, "ExtremeRoleId"), (missing_file, "MissingEnum")])

    # Assert
    assert ids == ["Sheriff", "Mayor"]


def test_build_expected_role_keys_for_normal_and_ghost_roles() -> None:
    # Arrange
    options = {"Range", "Count"}

    # Act
    normal_keys = build_expected_role_keys("Sheriff", "Crewmate", options)
    ghost_keys = build_expected_role_keys("Poltergeist", "GhostCrewmate", options)
    wisp_keys = build_expected_role_keys("Wisp", "Combination", options)

    # Assert
    assert "SheriffIntroDescription" in normal_keys
    assert "SheriffCount" in normal_keys
    assert "SheriffRange" in normal_keys
    assert "PoltergeistIntroDescription" not in ghost_keys
    assert "PoltergeistCount" in ghost_keys
    assert "WispIntroDescription" not in wisp_keys
    assert "WispCount" in wisp_keys


def test_load_resx_entries_and_base_filter(tmp_path: Path) -> None:
    # Arrange
    resx_dir = tmp_path / "resx"
    resx_dir.mkdir()
    (resx_dir / "Crewmate.resx").write_text(
        """<?xml version="1.0" encoding="utf-8"?>
<root>
  <data name="Sheriff" xml:space="preserve"><value>シェリフ</value></data>
  <data name="EmptyKey" xml:space="preserve"><value></value></data>
</root>""",
        encoding="utf-8",
    )
    (resx_dir / "Crewmate.en-US.resx").write_text(
        """<?xml version="1.0" encoding="utf-8"?>
<root>
  <data name="Sheriff" xml:space="preserve"><value>Sheriff</value></data>
</root>""",
        encoding="utf-8",
    )
    broken_file = resx_dir / "Broken.xml"
    broken_file.write_text("not xml", encoding="utf-8")

    # Act
    all_base = load_all_base_resx_entries(resx_dir)
    broken_entries = load_resx_entries(broken_file)
    missing_dir_entries = load_all_base_resx_entries(tmp_path / "nonexistent")

    # Assert
    assert set(all_base.keys()) == {"Crewmate"}
    assert all_base["Crewmate"] == {"Sheriff": "シェリフ", "EmptyKey": ""}
    assert broken_entries == {}
    assert missing_dir_entries == {}


def test_clean_translation_key_removes_tags_prefix_and_ignore_markers() -> None:
    # Arrange
    raw = "|ignore|- <color=#FFF>TargetKey</color> "

    # Act
    cleaned = clean_translation_key(raw)

    # Assert
    assert cleaned == "TargetKey"


def test_find_resx_issues_detects_empty_duplicate_values_and_duplicate_keys() -> None:
    # Arrange
    all_resx = {
        "Crewmate": {
            "KeyA": "同じ文言",
            "KeyEmpty": "   ",
            "SharedKey": "値1",
        },
        "Text": {
            "KeyB": "同じ文言",
            "KeyStrmiss": "STRMISS",
            "SharedKey": "値2",
            "langTranslate": "",
            "translatorMember": "",
        },
    }

    # Act
    issues = find_resx_issues(all_resx)

    # Assert
    assert [(e.resx_name, e.key) for e in issues.empty_entries] == [
        ("Crewmate", "KeyEmpty"),
        ("Text", "KeyStrmiss"),
    ]
    assert len(issues.duplicate_values) == 1
    assert issues.duplicate_values[0].value == "同じ文言"
    assert issues.duplicate_values[0].entries == [
        ("Crewmate", "KeyA"),
        ("Text", "KeyB"),
    ]
    assert len(issues.duplicate_keys) == 1
    assert issues.duplicate_keys[0].key == "SharedKey"
    assert issues.duplicate_keys[0].resx_names == ["Crewmate", "Text"]


def test_scan_tr_get_string_calls_extracts_strings_and_project_enums(
    tmp_path: Path,
) -> None:
    # Arrange
    code_dir = tmp_path / "ExtremeRoles"
    code_dir.mkdir()
    (code_dir / "Sample.cs").write_text(
        """
        public enum MyUnit : byte
        {
            Second = 0,
            Percentage = 1,
        }
        public sealed class Sample
        {
            void Run()
            {
                // Tr.GetString("CommentedOut");
                var a = Tr.GetString("helloKey");
                var b = Tr.GetString(
                    "<color=#FFF>formattedKey</color>", 1);
                var c = Tr.GetString(MyUnit.Second);
                var d = Tr.GetString(MyUnit.Percentage.ToString());
                var e = Tr.GetString(UnknownExternalEnum.Value);
            }
        }
        """,
        encoding="utf-8",
    )

    # Act
    enums = collect_project_enums([code_dir])
    scan_result = scan_tr_get_string_calls([code_dir], enums)

    # Assert
    assert "MyUnit" in enums
    assert [c.cleaned_key for c in scan_result.string_calls] == [
        "helloKey",
        "formattedKey",
    ]
    assert [(c.enum_name, c.value_name) for c in scan_result.enum_calls] == [
        ("MyUnit", "Second"),
        ("MyUnit", "Percentage"),
    ]
