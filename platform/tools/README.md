# Offline client-resource tooling

`client_resources.py` is a standard-library-only format validator and safe overlay packager. Its exact operations, observed DDJ discrepancy, source-format support and **NOT a PK2 writer / NOT native client acceptance** limits are documented in `Documentation/Release/CLIENT_RESOURCE_DELTA_TOOLING.md`.

Run `python3 -m unittest discover -s platform/tools/tests -v`. Outputs are exclusive/new files; no baseline/game file is overwritten. Existing DevKit DDJ/2DT examples are reference inputs only, not repackaged commercial product assets. `inspect-ddj --diagnose-legacy` reports a legacy length mismatch without approving it; strict packaging still rejects it.
