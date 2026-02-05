**SDK Specs**

**Approach**
The main goal was to create an SDK both simple to configure and use, where developers should drop a prefab and call clean code implementation.
For that, the system was designed with Singleton pattern in mind.
The following image represents the whole idea with other Modules (future implementation):

<img width="823" height="585" alt="arquitecture" src="https://github.com/user-attachments/assets/e40ae802-8b14-4b5c-878c-f86682e6a115" />

The main parts of the arquitecture are highlighted as follows:
- CoreSDK (singleton)
    An Unity Gameobject that persists the entire game lyfecycle. It is responsible for components initialization, configuration and feature flags.
- ResilientAnalytics (feature class)
    It is an opt-in feature to wrap the mocked unstable API to log events. It handles the async calls and the Circuit Breaker.
- SDKConfigAsset (Scriptable Object asset)
    It is the global configuration of the SDK. It is used to toggle features, define Circuit Breaker behavior, toggle logs and show specs.
    It can be created/managed via editor menu window.

**AI Usage**
  AI was used on the SDKStatusTool/SDKConfigTool, specifically to draw the needed fields (see FindProperty method on that file).

**Trade-offs**
  Even though Singleton pattern is sometimes hard to maitain mainly in big game codebases, it offers clean and simple implementation/usage.
  Having a global SDK configuration asset file could land to accidental changes/toggling, though it makes the system more user-friendly, both to manage and to learn.

**Edge Cases**
  There should be only one SDKConfigAsset.asset inside ScriptableObjects folder.

**Assumptions**
  Core should be as stable as possible with controlled and rare updates (Major).
  As the SDK grows and more features are added, studios will not need to worry about them.
  
**Improvements**
  As is, it would be benefitial for the system to separate the **_Measurements_** at SDKConfigAsset to a proper persistent place. That asset should be used ideally for configuration, not persistence.
  It would be benefitial to improve references (some are text based), making them strong or define and use a naming/pattern convention.

**Scalability**
  The idea behing this work is a tiny Core SDK with opt-in modules, where studios should use only what they actually need. For the purpose of this work, we have only one Analytics Module.
New modules can be added and enabled/disabled throught SDKConfig.
This approach favors maintainability and distribution, where only desired features should update if needed.
For versioning, ideally Semantic Version:
  - Patch (bug fixes)
  - Minor (feature scope)
  - Major (core scope)
