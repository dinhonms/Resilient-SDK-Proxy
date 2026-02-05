**SDK Specs**

**Approach**
<br>
The main goal was to create an SDK both simple to configure and use, where developers should drop a prefab and call clean code implementation.
For that, the system was designed with Singleton pattern in mind.
<br>
The following image represents the whole idea with other Modules (future implementation):

<img width="410" height="290" alt="arquitecture" src="https://github.com/user-attachments/assets/e40ae802-8b14-4b5c-878c-f86682e6a115" />

<br>
The main parts of the arquitecture are highlighted as follows:
<br>
- CoreSDK (singleton)
<br>
    An Unity Gameobject that persists the entire game lyfecycle. It is responsible for components initialization, configuration and feature flags.
<br>
- ResilientAnalytics (feature class)
<br>
    It is an opt-in feature to wrap the mocked unstable API to log events. It handles the async calls and the Circuit Breaker.
<br>
- SDKConfigAsset (Scriptable Object asset)
<br>
    It is the global configuration of the SDK. It is used to toggle features, define Circuit Breaker behavior, toggle logs and show specs.
    It can be created/managed via editor menu window.
<br>

**AI Usage**
<br>
  AI was used on the SDKStatusTool/SDKConfigTool, specifically to draw the needed fields (see FindProperty method on that file).
<br>

**Trade-offs**
<br>
  Even though Singleton pattern is sometimes hard to maitain mainly in big game codebases, it offers clean and simple implementation/usage.
  Having a global SDK configuration asset file could land to accidental changes/toggling, though it makes the system more user-friendly, both to manage and to learn.
<br>

**Edge Cases**
<br>
  There should be only one SDKConfigAsset.asset inside ScriptableObjects folder.
<br>

**Assumptions**
<br>
  Core should be as stable as possible with controlled and rare updates (Major).
<br>
  As the SDK grows and more features are added, studios will not need to worry about them.
<br>
  
**Improvements**
<br>
  As is, it would be benefitial for the system to separate the **_Measurements_** at SDKConfigAsset to a proper persistent place. That asset should be used ideally for configuration, not persistence.
<br>
  It would be benefitial to improve references on Editor tools (some are text based), making them strong or define and use a naming/pattern convention.
<br>

**Scalability**
<br>
  The idea behing this work is a tiny Core SDK with opt-in modules, where studios should use only what they actually need. For the purpose of this work, we have only one Analytics Module.
<br>
New modules can be added and enabled/disabled throught SDKConfig.
<br>
This approach favors maintainability and distribution, where only desired features should update if needed.
<br>

**Versioning**
<br>
For versioning, ideally Semantic Version:
<br>
_Patch_ (bug fixes)
<br>
_Minor_ (feature scope)
<br>
_Major_ (core scope)
<br>
