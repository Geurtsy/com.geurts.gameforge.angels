# Steam preparation 0.10.0
GDD imports retry only transient Windows error 1175, at most five replacements with fresh expected-byte and path checks. Persistent/other errors remain visible; concurrent edits are preserved. The complete import is not retried.

This release is prepared for Steam development on Windows x64. God remains the shared foundation; the Steam provider and concrete peer integrations retain optional lifetimes. BigBang, Angels and the passive compatibility adapter remain Editor-only.

The minimum Unity Editor is 6000.6.3f1. Source-bound results record 378 successful owning Editor/recipe checks with 3 conditional skips at the minimum, and 77 scoped successful checks on 6000.6.5f1. Every claimed Windows backend is built with High stripping and run in a fresh process: 75 lifecycle checks, 10 write-phase checks and 3 independent cold-read checks pass for each backend on each Editor. These are actual local headless player executions, not rendered overlay or hardware acceptance.

The [current validation record](AIUsabilityValidation.json) identifies exact tested source fingerprints, literal examples, licensed vendor preservation, accepted artifacts and superseded attempts. Documentation-only publication commits preserve the tested C# fingerprint. The shared Editor suite uses complete dependency fixtures; consumer projects retain their own configuration and explicit adoption boundary.

No game AppID or partner account is available for this delivery. Real native/overlay, published service, cloud/depot and clean-machine checks remain pending. Local native activation stays off. Full physical input, skin/DPI and playback/device matrices and untested future Editors remain unverified.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageVersion": "0.10.0",
  "dependencies": {
    "com.geurts.gameforge.god": "0.42.0",
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.unitywebrequest": "1.0.0",
    "com.unity.modules.unitywebrequestaudio": "1.0.0"
  },
  "packageId": "com.geurts.gameforge.angels"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
