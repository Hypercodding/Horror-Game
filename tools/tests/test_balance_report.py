from tools.hl.balance_report import render

HEADER = "law_a,law_b,law_c,runs,win_rate,wipe_rate,timeout_rate,mean_end_s,mean_downs\n"


def test_report_compares_sweeps_and_lists_outliers(tmp_path):
    before = tmp_path / "before.csv"
    after = tmp_path / "after.csv"
    before.write_text(HEADER + "law.a,law.b,law.c,20,0.1,0.2,0.7,900,4\nlaw.a,law.b,law.d,20,0.5,0.5,0,700,5\n")
    after.write_text(HEADER + "law.a,law.c,law.b,20,0.4,0.3,0.3,800,4\nlaw.a,law.b,law.d,20,0.95,0.05,0,600,2\n")
    text = render([before, after])
    assert "| before | 2 | 30% |" in text
    assert "Outliers remaining in after (1)" in text
    assert "| a, b, d | 95% |" in text  # set order in the CSV does not matter for matching
    assert "| 50% |" in text.split("Outliers")[1]  # win rate before for the remaining outlier
