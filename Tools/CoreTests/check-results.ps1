# Fails unless the test result file holds exactly the expected number of tests and all of them passed.
# This catches tests that silently stop being found, which 'dotnet test' reports as success.
param([Parameter(Mandatory)] [string] $Path)
$ErrorActionPreference = 'Stop'

# Change this only in the same commit that adds or removes Core tests on purpose.
$expected = 582

$run = ([xml](Get-Content -LiteralPath $Path -Raw -Encoding UTF8)).TestRun
$results = @($run.Results.UnitTestResult | Where-Object { $_ })
$passed = @($results | Where-Object { $_.outcome -eq 'Passed' })
$counters = $run.ResultSummary.Counters
Write-Host "Listed: $($results.Count) tests, $($passed.Count) passed. Summary: total $($counters.total), passed $($counters.passed), failed $($counters.failed), run $($run.ResultSummary.outcome)."

$results | Where-Object { $_.outcome -ne 'Passed' } | ForEach-Object { Write-Host "$($_.outcome): $($_.testName)" }
if ($results.Count -ne $expected -or $passed.Count -ne $expected -or
    $counters.total -ne $expected -or $counters.passed -ne $expected -or $counters.failed -ne 0 -or
    $run.ResultSummary.outcome -ne 'Completed') {
    throw "Expected exactly $expected tests, all passed."
}
