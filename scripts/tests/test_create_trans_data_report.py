"""create_trans_data_report.py のユニットテスト。"""

from pathlib import Path

from pytest import CaptureFixture, MonkeyPatch

import create_trans_data_report
from search_lock_translations import FullTranslationCheckReport


def test_output_md_report_includes_search_lock_translations(
    tmp_path: Path, monkeypatch: MonkeyPatch
) -> None:
    # Arrange
    monkeypatch.setattr(create_trans_data_report, "WORKING_DIR", tmp_path)
    monkeypatch.setattr(
        create_trans_data_report,
        "check_all_translations",
        lambda strict_team=False: FullTranslationCheckReport(
            checked_role_count=3,
            checked_tr_string_count=5,
            checked_tr_enum_count=1,
        ),
    )

    # Act
    create_trans_data_report.output_md_report("success", [], [])

    # Assert
    comment_path = tmp_path / ".github" / "workflows" / "comment.md"
    content = comment_path.read_text(encoding="utf-8")
    assert "### GitHub Actions MSBuilds" in content
    assert "Build Result : success" in content
    assert "### Search Lock Translations Report" in content
    assert "役職翻訳チェック (3 件)" in content


def test_output_md_report_handles_search_lock_exception(
    tmp_path: Path, monkeypatch: MonkeyPatch, capsys: CaptureFixture[str]
) -> None:
    # Arrange
    monkeypatch.setattr(create_trans_data_report, "WORKING_DIR", tmp_path)

    def _raise_error(strict_team: bool = False) -> FullTranslationCheckReport:
        raise RuntimeError("boom")

    monkeypatch.setattr(
        create_trans_data_report, "check_all_translations", _raise_error
    )

    # Act
    create_trans_data_report.output_md_report("failure", [], [])
    err = capsys.readouterr().err

    # Assert
    comment_path = tmp_path / ".github" / "workflows" / "comment.md"
    content = comment_path.read_text(encoding="utf-8")
    assert "Warning: Failed to run search_lock_translations: boom" in err
    assert "Warning: Failed to run search_lock_translations: boom" in content
