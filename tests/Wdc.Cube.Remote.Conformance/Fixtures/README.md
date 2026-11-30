# Conformance fixtures

The fixtures of the bridge protocol, version 1, as the Kotlin implementation (`wdc-cube-kotlin`,
`cube.remote/conformance`) publishes them, with the specification of each step:

- `host/*.json`: messages a client sends, and the answers a host must give, against the conformance application
  (`ConformanceApp`). `HostConformanceTests` runs them.
- `client/*.json`: messages a client receives, what the user does, and what the client must send and show.
  `ClientConformanceTests` runs them.

Keep them byte for byte as they are there: a change in the protocol is made there first.
