# CK.AppBuilder.Abstractions

The levels of the CKomposable configuration that have configurable packages (the party features, the client features) and
the entry point of the generated code of an App. The configuration itself (the configurable types: the configurable real
objects, the configurable singletons, the configurable packages and their options; the configuration models and
attributes, the compiled configuration) is declared in CK.Abstractions, see
[its configuration](../CK.Abstractions/Configuration/README.md). Like CK.Abstractions, this package holds almost no
logic: the App builder (CK.AppBuilder), the engines and the tools (the configurator) give these declarations their
meaning. The run time reads the generated code of an App through [`ICKomposableMap`](ICKomposableMap.cs) (see
[The generated map](#the-generated-map)).

## The two levels

The configurable packages apply at two levels. Each level has its configurable packages (a package decorated by the
attribute of its level), their options (packages configured in the section of their owner) and an owner kind (what the
options of the level attach to):

| Level | Configurable package | Option attribute | Owner kind | Built by |
|---|---|---|---|---|
| Party features | [`[PartyFeature]`](Party/PartyFeatureAttribute.cs) | [`[PartyFeatureOption]`](Party/PartyFeatureOptionAttribute.cs) | [`IApplicationIdentityFeatureDriver`](Party/IApplicationIdentityFeatureDriver.cs) | the AppIdentity engine, per party |
| Client features | [`[PartyClientFeature]`](PartyClient/PartyClientFeatureAttribute.cs) | [`[PartyClientFeatureOption]`](PartyClient/PartyClientFeatureOptionAttribute.cs) | [`IPartyClientFeature`](PartyClient/IPartyClientFeature.cs) | the AppIdentity engine, per client of a party |

The party features and the client features are both party components ([`IPartyComponent`](Party/IPartyComponent.cs)): their options are
[`IPartyComponentOption<TOwner>`](Party/IPartyComponentOption.cs). A client also states facts about itself with
[`[PartyClientFact]`](PartyClient/PartyClientFactAttribute.cs) (a key and an optional value).

## The generated map

[`ICKomposableMap`](ICKomposableMap.cs) is the entry point of the generated code of an App: the engine implements it, and
the host loads it before anything else (before its configuration and its DI container). It exposes the
`CompiledConfiguration` of the App (see [the compiled configuration](../CK.Abstractions/Configuration/README.md#the-compiled-configuration)).
