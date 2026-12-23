# Repository guidance

Before investigating a report, read [compatibility and issue tracking](docs/verification/README.md) and search the [issue register](docs/verification/issues.json). Check the relevant pairing and shared subsystem evidence. Identify the affected release and distinguish released fixes from pending commits. Reopen completed investigations only for a concrete new symptom, missing coverage or relevant code change.

After confirming a finding or correction, update the canonical issue and evidence records. Keep automated results separate from manual acceptance and preserve older results. Flag affected observations as potentially stale when their implementation changes. Regenerate and validate the derived summary using the commands in the tracking guide.
