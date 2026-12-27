# Coverage Gates — Azure Pipelines

## Collect with Coverlet

```xml
<!-- tests/Directory.Build.props — applies to every test project -->
<Project>
  <ItemGroup>
    <PackageReference Include="coverlet.collector" Version="6.*" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

```yaml
- task: DotNetCoreCLI@2
  displayName: 'Test with coverage'
  inputs:
    command: test
    arguments: >
      --configuration $(buildConfiguration)
      --collect:"XPlat Code Coverage"
      --results-directory $(Agent.TempDirectory)/TestResults
      --logger trx
```

## Exclude what you cannot meaningfully test

```xml
<!-- tests/*/runsettings or coverlet.runsettings -->
<RunSettings>
  <DataCollectionRunSettings>
    <DataCollectors>
      <DataCollector friendlyName="XPlat code coverage">
        <Configuration>
          <Exclude>[*]*.Migrations.*,[*]Program,[*]*DependencyInjection</Exclude>
          <ExcludeByAttribute>GeneratedCodeAttribute,CompilerGeneratedAttribute</ExcludeByAttribute>
          <ExcludeByFile>**/Migrations/*.cs</ExcludeByFile>
          <Format>cobertura</Format>
        </Configuration>
      </DataCollector>
    </DataCollectors>
  </DataCollectionRunSettings>
</RunSettings>
```

EF Core migrations, DI registration, and `Program.cs` inflate or deflate the
number without saying anything about test quality. Exclude them explicitly so
the reported figure means something.

## Publish and gate

```yaml
- script: |
    dotnet tool install -g dotnet-reportgenerator-globaltool
    reportgenerator \
      -reports:'$(Agent.TempDirectory)/TestResults/**/coverage.cobertura.xml' \
      -targetdir:'$(Build.ArtifactStagingDirectory)/coverage' \
      -reporttypes:'Cobertura;HtmlInline_AzurePipelines' \
      -assemblyfilters:'-*.Tests'
  displayName: 'Merge coverage reports'

- task: PublishCodeCoverageResults@2
  inputs:
    summaryFileLocation: '$(Build.ArtifactStagingDirectory)/coverage/Cobertura.xml'
    failIfCoverageEmpty: true

- script: |
    dotnet test --collect:"XPlat Code Coverage" \
      -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Threshold=80 \
         DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.ThresholdType=line
  displayName: 'Enforce 80% line coverage'
```

Alternatively, enforce per project in the `.csproj` so the gate also fires locally:

```xml
<PropertyGroup>
  <Threshold>80</Threshold>
  <ThresholdType>line,branch</ThresholdType>
  <ThresholdStat>total</ThresholdStat>
</PropertyGroup>
```

## Thresholds that reflect reality

| Layer | Line target | Why |
|---|---|---|
| Domain | 90%+ | Pure logic, no infrastructure — there is no excuse |
| Application (handlers, validators) | 80% | Orchestration; some error paths are hard to force |
| Infrastructure (repositories) | 60% | Covered by integration tests, which coverage tools undercount |
| API (controllers) | 50% | Thin by design; covered end-to-end by `WebApplicationFactory` |

A single global number pushes teams to write assertion-free tests over
`Program.cs` to make the bar. Set the gate per assembly with
`-assemblyfilters` and raise it as the suite matures.

## Ratchet, do not freeze

Fail the build when coverage drops below the **previous** build, not below an
aspirational constant. A team inheriting a suite at 42% cannot reach 80% in one
sprint, and a permanently red pipeline stops being read.

```yaml
- script: |
    current=$(grep -oP 'line-rate="\K[0-9.]+' coverage/Cobertura.xml | head -1)
    baseline=$(cat .coverage-baseline 2>/dev/null || echo 0)
    awk -v c="$current" -v b="$baseline" 'BEGIN { exit (c >= b) ? 0 : 1 }' \
      || { echo "Coverage dropped: $current < $baseline"; exit 1; }
    echo "$current" > .coverage-baseline
  displayName: 'Coverage must not regress'
```

## What coverage does not tell you

100% line coverage with no assertions is 0% verification. Coverage is a
*negative* signal: low coverage proves code is untested; high coverage proves
nothing about test quality. Pair the gate with mutation testing (Stryker.NET)
if you need a real quality number.
