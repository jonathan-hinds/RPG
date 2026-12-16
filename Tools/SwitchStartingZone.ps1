# Use only for the December 15 Valley and Highlands release pair.
[CmdletBinding(SupportsShouldProcess)]
param([Parameter(Mandatory)][ValidateSet("Valley","Highlands")][string]$Zone)

$ErrorActionPreference = "Stop"
$zoneName = $Zone.ToLowerInvariant()
$folder = if ($zoneName -eq "valley") { "BoarUpdate" } else { "Oathfire" }
$client = Join-Path ([Environment]::GetFolderPath("MyDocuments")) "RPG Clone Builds\Dedicated-2026-12-15-$folder\Client\RPG Clone.exe"
if (!(Test-Path -LiteralPath $client -PathType Leaf)) { throw "Matching client missing at $client" }
if (!$PSCmdlet.ShouldProcess("Virginia test realm", "Drain, back up, switch to $zoneName and verify readiness")) { return }

$connection = @("-o", "BatchMode=yes", "-o", "ConnectTimeout=12", "-o", "StrictHostKeyChecking=yes",
    "-o", "KexAlgorithms=curve25519-sha256", "-o", "UserKnownHostsFile=$HOME/.ssh/rpg_clone_ovh_known_hosts",
    "-i", "$HOME/.ssh/rpg_clone_ovh_deploy", "ubuntu@135.148.16.173")
& ssh.exe @connection "sudo -n /opt/rpg-clone/releases/dedicated-20261215-11/Api/switch_starting_zone.sh $zoneName"
if ($LASTEXITCODE -ne 0) { throw "Switch did not confirm readiness. Check the current symlink and health before retrying." }
Write-Output "Matching client is $client"
Write-Output "For future builds, match UseHighlands in MMORealmConfiguration.cs to this release and run Tools > RPG Clone > Dedicated > Sync realm build scenes in Unity."
