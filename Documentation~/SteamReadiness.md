# Steam preparation 0.12.0
GDD imports retry only transient Windows error 1175, at most five replacements with fresh expected-byte and path checks. Persistent/other errors remain visible; concurrent edits are preserved. The complete import is not retried.

This release is prepared for Steam development on Windows x64. God remains the shared foundation; the Steam provider and concrete peer integrations retain optional lifetimes. BigBang, Angels and the passive compatibility adapter remain Editor-only.

The minimum Unity Editor is 6000.6.3f1. This Editor-only release passed fourteen focused native EditMode cases, including actual multi-file/single-file picker acceptance, cancellation and the public integration recipe. Both owning assemblies and literal supported examples compiled with zero diagnostics under warnings as errors. Visual checks are not performed or required by current Commandments. Exact source, dependencies and limits are in the current validation record. No new runtime/player, account or Steam-native acceptance is claimed.

The [current validation record](AIUsabilityValidation.json) identifies exact tested source fingerprints, literal examples, licensed vendor preservation, accepted artifacts and superseded attempts. Documentation-only publication commits preserve the tested C# fingerprint. The shared Editor suite uses complete dependency fixtures; consumer projects retain their own configuration and explicit adoption boundary.

No game AppID or partner account is available for this delivery. Real native/overlay, published service, cloud/depot and clean-machine checks remain pending. Local native activation stays off. Full physical input, skin/DPI and playback/device matrices and untested future Editors remain unverified.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageVersion": "0.12.0",
  "dependencies": {
    "com.geurts.gameforge.god": "0.44.0",
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.unitywebrequest": "1.0.0",
    "com.unity.modules.unitywebrequestaudio": "1.0.0"
  },
  "packageId": "com.geurts.gameforge.angels"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
