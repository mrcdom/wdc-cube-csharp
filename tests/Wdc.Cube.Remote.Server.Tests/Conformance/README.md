# Conformance fixtures

`host/*.json` are the host fixtures of the bridge protocol, version 1, as the Kotlin implementation
(`wdc-cube-kotlin`, `cube.remote/conformance`) publishes them: messages a client sends, and the answers a host must
give, against the conformance application (`ConformanceApp`). `HostConformanceTests` runs each one on a new session.
Keep them byte for byte as they are there: a change in the protocol is made there first.
