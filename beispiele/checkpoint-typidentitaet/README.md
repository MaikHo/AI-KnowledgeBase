# Labor: Typidentität in Workflow-Checkpoints

Eigenlauf unter Linux x64 mit SDK 10.0.404 am 09.12.2026. Nur synthetische Typkennungen, kein Modellaufruf. Der Test serialisiert und deserialisiert `TypeId` aus dem echten NuGet-Paket; er vergleicht **keinen vollständigen Checkpoint**. Die absichtlich andere Assembly-Version ist eine synthetische Metadatenvariation, keine zweite tatsächlich geladene Assembly.

```sh
export DOTNET_CLI_TELEMETRY_OPTOUT=1
for version in 1.9.0 1.29.0; do
  dotnet restore --locked-mode --source https://api.nuget.org/v3/index.json -p:WorkflowsVersion="$version" -p:NuGetLockFilePath="lock-$version.json" || exit
  dotnet run --no-restore -p:WorkflowsVersion="$version" -p:NuGetLockFilePath="lock-$version.json" -- "$version" || exit
done
```

| Probe | 1.9.0 | 1.29.0 |
|---|---:|---:|
| Unverändert | true | true |
| Nur Assembly-Version anders | false | true |
| Anderer Assembly-Name | false | false |
| Anderer Typ | false | false |

Die historische Version dient ausschließlich als Vergleich. Grenzen und nächster Abnahmeschritt: [Fachnotiz](../../wissen/agentic/workflow-checkpoints.md#typidentität-im-checkpoint-ist-kein-migrationsvertrag).
