"""search_lock_translations.py のユニットテスト。"""

from pathlib import Path

from pytest import CaptureFixture, MonkeyPatch

from search_lock_translations import (
    check_all_translations,
    check_role_translation,
    format_report,
    main,
)
from trans_lib.resx import load_all_base_resx_entries


def _create_role_file(base_dir: Path, rel_path: str, content: str) -> Path:
    file_path = base_dir / rel_path
    file_path.parent.mkdir(parents=True, exist_ok=True)
    file_path.write_text(content, encoding="utf-8")
    return file_path


def _create_resx_file(base_dir: Path, name: str, entries: dict[str, str]) -> Path:
    resx_dir = base_dir / "ExtremeRoles" / "Translation" / "resx"
    resx_dir.mkdir(parents=True, exist_ok=True)
    data_xml = "\n".join(
        f'  <data name="{key}" xml:space="preserve"><value>{val}</value></data>'
        for key, val in entries.items()
    )
    file_path = resx_dir / f"{name}.resx"
    file_path.write_text(
        f'<?xml version="1.0" encoding="utf-8"?>\n<root>\n{data_xml}\n</root>\n',
        encoding="utf-8",
    )
    return file_path


def _create_enum_files(
    base_dir: Path, role_ids: list[str], ghost_ids: list[str]
) -> None:
    role_mgr = base_dir / "ExtremeRoles" / "Roles" / "ExtremeRoleManager.cs"
    role_mgr.parent.mkdir(parents=True, exist_ok=True)
    entries = ",\n    ".join(["Null = -100", "VanillaRole = 50", *role_ids])
    role_mgr.write_text(
        f"public enum ExtremeRoleId : int\n{{\n    {entries}\n}}\n",
        encoding="utf-8",
    )

    ghost_mgr = base_dir / "ExtremeRoles" / "GhostRoles" / "ExtremeGhostRoleManager.cs"
    ghost_mgr.parent.mkdir(parents=True, exist_ok=True)
    g_entries = ",\n    ".join(["VanillaRole = 0", *ghost_ids])
    ghost_mgr.write_text(
        f"public enum ExtremeGhostRoleId : byte\n{{\n    {g_entries}\n}}\n",
        encoding="utf-8",
    )


def test_check_role_translation_all_present(
    tmp_path: Path, monkeypatch: MonkeyPatch
) -> None:
    # Arrange
    monkeypatch.chdir(tmp_path)
    _create_role_file(
        tmp_path,
        "ExtremeRoles/Roles/Solo/Crewmate/HeroRole.cs",
        """
        public sealed class HeroRole : SingleRoleBase
        {
            public enum Option { Range }
            void Create() { f.CreateFloatOption(Option.Range); }
        }
        """,
    )
    _create_resx_file(
        tmp_path,
        "Crewmate",
        {
            "Hero": "ヒーロー",
            "HeroFullDescription": "詳細",
            "HeroShortDescription": "短縮",
            "HeroIntroDescription": "イントロ",
            "HeroRange": "範囲",
        },
    )
    all_resx = load_all_base_resx_entries()

    # Act
    result = check_role_translation("Hero", all_resx, strict_team=False)

    # Assert
    assert not result.has_issues
    assert result.team_name == "Crewmate"
    assert result.missing_keys == []
    assert result.empty_or_strmiss_keys == []


def test_check_role_translation_detects_missing_empty_and_unimplemented(
    tmp_path: Path, monkeypatch: MonkeyPatch
) -> None:
    # Arrange
    monkeypatch.chdir(tmp_path)
    _create_role_file(
        tmp_path,
        "ExtremeRoles/Roles/Solo/Impostor/Viper.cs",
        """
        public sealed class Viper : SingleRoleBase
        {
            public enum ViperOption { CoolTime, UnimplementedOpt }
            void Create() { f.CreateFloatOption(ViperOption.CoolTime); }
        }
        """,
    )
    _create_resx_file(
        tmp_path,
        "Impostor",
        {
            "Viper": "バイパー",
            "ViperFullDescription": "STRMISS",
            "ViperShortDescription": "   ",
        },
    )
    all_resx = load_all_base_resx_entries()

    # Act
    result = check_role_translation("Viper", all_resx, strict_team=False)

    # Assert
    assert result.has_issues
    assert result.unimplemented_options == ["UnimplementedOpt"]
    assert result.missing_keys == ["ViperIntroDescription", "ViperCoolTime"]
    assert result.empty_or_strmiss_keys == [
        "ViperFullDescription",
        "ViperShortDescription",
    ]


def test_check_role_translation_strict_team_vs_fallback(
    tmp_path: Path, monkeypatch: MonkeyPatch
) -> None:
    # Arrange
    monkeypatch.chdir(tmp_path)
    _create_role_file(
        tmp_path,
        "ExtremeRoles/Roles/Solo/Liberal/Leader.cs",
        "public sealed class Leader : SingleRoleBase { }",
    )
    _create_resx_file(
        tmp_path,
        "Liberal",
        {
            "LeaderFullDescription": "詳細",
            "LeaderShortDescription": "短縮",
            "LeaderIntroDescription": "イントロ",
        },
    )
    _create_resx_file(tmp_path, "Text", {"Leader": "リーダー"})
    all_resx = load_all_base_resx_entries()

    # Act
    fallback_result = check_role_translation("Leader", all_resx, strict_team=False)
    strict_result = check_role_translation("Leader", all_resx, strict_team=True)

    # Assert
    assert not fallback_result.has_issues
    assert strict_result.has_issues
    assert strict_result.missing_keys == ["Leader"]


def test_check_all_translations_passes_when_everything_valid(
    tmp_path: Path, monkeypatch: MonkeyPatch, capsys: CaptureFixture[str]
) -> None:
    # Arrange
    monkeypatch.chdir(tmp_path)
    _create_enum_files(tmp_path, ["Alpha"], ["BetaGhost"])
    _create_role_file(
        tmp_path,
        "ExtremeRoles/Roles/Solo/Crewmate/Alpha.cs",
        """
        public enum SharedUnit : byte { Second }
        public sealed class Alpha : SingleRoleBase
        {
            void Use()
            {
                _ = Tr.GetString("commonText");
                _ = Tr.GetString(SharedUnit.Second);
            }
        }
        """,
    )
    _create_role_file(
        tmp_path,
        "ExtremeRoles/GhostRoles/Impostor/BetaGhost.cs",
        "public sealed class BetaGhost : GhostRoleBase { }",
    )
    _create_resx_file(
        tmp_path,
        "Crewmate",
        {
            "Alpha": "アルファ",
            "AlphaFullDescription": "詳細",
            "AlphaShortDescription": "短縮",
            "AlphaIntroDescription": "イントロ",
        },
    )
    _create_resx_file(
        tmp_path,
        "GhostImpostor",
        {
            "BetaGhost": "ベータ",
            "BetaGhostFullDescription": "ゴースト詳細",
            "BetaGhostShortDescription": "ゴースト短縮",
        },
    )
    _create_resx_file(
        tmp_path,
        "Text",
        {
            "commonText": "共通",
            "Second": "秒",
        },
    )

    # Act
    exit_code = main()
    out = capsys.readouterr().out

    # Assert
    assert exit_code == 0
    assert "OK: 役職の翻訳キー漏れはありません。" in out
    assert "OK: 未登録・未翻訳のキーはありません。" in out
    assert "OK: 未登録・未翻訳の Enum.Value キーはありません。" in out
    assert "OK: 空白/STRMISS のエントリーはありません。" in out


def test_check_all_translations_detects_tr_calls_and_resx_duplicates(
    tmp_path: Path, monkeypatch: MonkeyPatch, capsys: CaptureFixture[str]
) -> None:
    # Arrange
    monkeypatch.chdir(tmp_path)
    _create_enum_files(tmp_path, ["Alpha"], [])
    _create_role_file(
        tmp_path,
        "ExtremeRoles/Roles/Solo/Crewmate/Alpha.cs",
        """
        public enum MyUnit : byte { MissingUnit, EmptyUnit }
        public sealed class Alpha : SingleRoleBase
        {
            void Use()
            {
                _ = Tr.GetString("missingLiteral");
                _ = Tr.GetString("emptyLiteral");
                _ = Tr.GetString(MyUnit.MissingUnit);
                _ = Tr.GetString(MyUnit.EmptyUnit.ToString());
            }
        }
        """,
    )
    _create_resx_file(
        tmp_path,
        "Crewmate",
        {
            "Alpha": "アルファ",
            "AlphaFullDescription": "同じ説明",
            "AlphaShortDescription": "同じ説明",
            "AlphaIntroDescription": "イントロ",
        },
    )
    _create_resx_file(
        tmp_path,
        "Text",
        {
            "emptyLiteral": "",
            "EmptyUnit": "STRMISS",
        },
    )

    # Act
    report = check_all_translations(strict_team=False)
    formatted = format_report(report)
    exit_code = main()
    _ = capsys.readouterr()

    # Assert
    assert exit_code == 1
    assert report.has_errors
    assert [i.key for i in report.missing_tr_strings] == ["missingLiteral"]
    assert [i.key for i in report.empty_tr_strings] == ["emptyLiteral"]
    assert [i.key for i in report.missing_tr_enums] == ["MissingUnit"]
    assert [i.key for i in report.empty_tr_enums] == ["EmptyUnit"]
    assert len(report.resx_issues.empty_entries) == 2
    assert len(report.resx_issues.duplicate_values) == 1
    assert "missingLiteral" in formatted
    assert "MyUnit.MissingUnit" in formatted
    assert "[同じ値(重複値)]" not in formatted


def test_ignored_keys_and_wisp_are_skipped(
    tmp_path: Path, monkeypatch: MonkeyPatch
) -> None:
    # Arrange
    monkeypatch.chdir(tmp_path)
    _create_enum_files(tmp_path, ["Yardbird", "Wisp"], [])
    _create_role_file(
        tmp_path,
        "ExtremeRoles/Roles/Solo/Crewmate/Yardbird.cs",
        """
        public sealed class Yardbird : SingleRoleBase
        {
            void Use() { _ = Tr.GetString("langTranslate"); }
        }
        """,
    )
    _create_role_file(
        tmp_path,
        "ExtremeRoles/Roles/Combination/Wisp.cs",
        "public sealed class Wisp : GhostRoleBase { }",
    )
    _create_resx_file(
        tmp_path,
        "Crewmate",
        {
            "Yardbird": "ヤードバード",
            "YardbirdFullDescription": "詳細",
            "YardbirdShortDescription": "短縮",
        },
    )
    _create_resx_file(
        tmp_path,
        "Combination",
        {
            "Wisp": "ウィスプ",
            "WispFullDescription": "詳細",
            "WispShortDescription": "短縮",
        },
    )
    _create_resx_file(
        tmp_path,
        "Text",
        {
            "langTranslate": "",
            "translatorMember": "",
        },
    )

    # Act
    report = check_all_translations(strict_team=False)

    # Assert
    assert not report.has_errors
    assert report.role_issue_results == []
    assert report.empty_tr_strings == []
    assert report.resx_issues.empty_entries == []


def test_check_all_translations_ignores_xion_and_scavenger(
    tmp_path: Path, monkeypatch: MonkeyPatch
) -> None:
    # Arrange
    monkeypatch.chdir(tmp_path)
    _create_enum_files(tmp_path, ["Xion", "Scavenger", "Sheriff"], [])
    _create_role_file(
        tmp_path,
        "ExtremeRoles/Roles/Solo/Crewmate/Sheriff.cs",
        "public sealed class Sheriff : SingleRoleBase { }",
    )
    _create_resx_file(
        tmp_path,
        "Crewmate",
        {
            "Sheriff": "シェリフ",
            "SheriffFullDescription": "詳細",
            "SheriffShortDescription": "短縮",
            "SheriffIntroDescription": "イントロ",
        },
    )

    # Act
    report = check_all_translations(strict_team=False)

    # Assert
    assert not report.has_errors
    assert report.checked_role_count == 1
    assert [r.role_id for r in report.role_results] == ["Sheriff"]
