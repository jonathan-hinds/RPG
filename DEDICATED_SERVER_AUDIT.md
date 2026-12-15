# Dedicated server migration audit and deployment proposal

## Implementation update — December 14, 2026

The baseline audit below records the state **before** this migration. Its statements about missing builds, unchanged gameplay code, closed game ports and proposed Google Cloud resources are historical and superseded by this update.

The working tree now contains the dedicated realm implementation, authenticated server-owned persistence, explicit groups and Linux/Windows build tools. The existing Virginia VPS runs the real Linux Unity server and HTTPS API under systemd. All 69 enemy navigation agents were observed on the baked navigation mesh. The existing order quoted $5.35/month including tax; no extra paid infrastructure was acquired. Capacity and geographic gameplay remain subject to actual player tests.

See [Server/MIGRATION.md](Server/MIGRATION.md) for the subsystem change map, and [Server/README.md](Server/README.md) for deployment, rollback, validation results and the complete two-account acceptance checklist. No Git staging, commits, pushes or destructive Git operations were performed. Original source and a successfully built legacy client are preserved outside this repository. Legacy cloud saves remain unchanged; dedicated test progress is stored separately.

This is an implemented test candidate, **not** a completed two-account/all-quest acceptance report. The existing EditMode suite returned 206 passes and two presentation failures. Player bots from the earlier discussion are not implemented.

## Historical baseline audit

December 15 follow-up: [quest, loot and NPC targeting corrections](Server/QUEST_LOOT_FIX.md) document the broad instance-identity correction, matching protocol-2 builds and deployed release. The historical audit below remains a pre-migration record.

Prepared December 14, 2026. Source revision: `3b4e081`.

## Current budget and provider decision

The user specified a **$20/month total ceiling**, preferably lower, and has purchased **OVHcloud VPS-1** for initial testing. This supersedes the Google Cloud recommendation and cost envelope below. The source audit remains applicable; the initial infrastructure should now target one Linux VPS with a local transactional database and backups, without paid Google Cloud dependencies.

VPS-2 is advertised with 4 virtual cores, 8 GB RAM, and 75 GB NVMe storage. The $8.50/month starting rate is associated with a 12-month commitment in the inspected configurator. Prefer no commitment during performance validation and verify its actual monthly total, taxes, and renewal terms before ordering. [VPS configurator](https://us.ovhcloud.com/vps/configurator/?os=option-linux&planCode=vps-2027-model2)

The players are primarily on the US East Coast, with one in Tennessee and one on the West Coast. **Vint Hill, Virginia** is the preferred starting region, subject to measured latency. A later live check through the user's browser explicitly showed VPS-2 and VPS-3 unavailable in the listed North American locations. VPS-1 in Vint Hill was selectable with 2 virtual cores, 4 GB RAM, 40 GB NVMe storage and 500 Mbps bandwidth. This is a smaller test candidate, not verified capacity for the game. Availability is a point-in-time observation, not a continuing guarantee.

The user authorized preparing the dedicated server migration for VPS-1 within a **$20 total monthly ceiling**, and explicitly requested acquiring the environment before gameplay-code changes. The fallback commit remains `3b4e081` (`WORLD UPDATES`). The user completed the prepared order for **one VPS-1, US-EAST-VA, Ubuntu 24.04, no commitment, no paid add-ons**. The reviewed summary displayed **$5.35/month before tax, $0.00 tax, $5.35/month including tax**, with Standard Automated Backup shown as offered under a promotion. Review the eventual renewal terms rather than assuming the promotion is permanent. Delivery is verified in the VPS-specific OVHcloud console: the server is Active in Virginia with Ubuntu 24.04, 2 vCores, 4 GB RAM, a 40 GB local disk and Standard backup. The billing/home service widgets still incorrectly appeared empty, so use the Bare Metal Cloud > VPS section for delivery status. Key-based administrative SSH access and the OS preparation below are now verified; no gameplay code changed.

A deployment-specific Ed25519 key was generated at `C:/Users/jonsw/.ssh/rpg_clone_ovh_deploy`, outside the repository. Its private-file permissions are restricted to the local user and SYSTEM. Public fingerprint: `SHA256:JKHkMba6oOnxiK/GR4dtpPo9zhR3FZAscZI7b2pteto`. Do not print, upload or commit the private key. Linux Dedicated Server support is still absent from the inspected Unity editor installation and must be installed before producing the Linux build.

The original interactive PowerShell helper stopped before host trust/login and is superseded. With the user's explicit authorization, a local bootstrap used the copied temporary password only for authentication, handled its enforced expiry, generated a replacement, installed the deployment public key and verified a separate key-only login. Neither password was printed or put in this repository. Access status is recorded in `C:/Users/jonsw/.ssh/rpg_clone_ovh_setup_status.json`. The generated replacement password has an encrypted recovery file at `C:/Users/jonsw/.ssh/rpg_clone_ovh_recovery_password.enc.json`, protected by local file permissions and encryption derived from the private deployment key. Password SSH is now disabled; routine administration uses the key. Keep a secure independent backup of the private key: the encrypted recovery file alone cannot recover it. Provider recovery remains the fallback for a lost key.

## Verified VPS access and OS baseline

Verified December 14, 2026 through a fresh SSH connection after hardening:

- Server: `vps-6aa03d45.vps.ovh.us`, IPv4 `135.148.16.173`, Ubuntu login `ubuntu`, US-EAST-VA.
- Ubuntu 24.04.4 LTS, 2 virtual CPUs, 3819 MiB RAM, approximately 36 GiB free on the root disk. No swap configured; game capacity remains unmeasured.
- Deployment key login and noninteractive `sudo` work. Server Ed25519 fingerprint: `SHA256:7rDcVG44Wm7ckERjQJ1JEUBI5355N13s7bufWkFmbE0`. The dedicated known-hosts file is `C:/Users/jonsw/.ssh/rpg_clone_ovh_known_hosts`; do not bypass changed-key warnings.
- SSH configuration passed `sshd -t`; effective settings disable root, password and keyboard-interactive login, and enable public-key login. SSH was reloaded and a new login succeeded.
- UFW is active, with incoming traffic denied except OpenSSH on IPv4/IPv6. No game port is open yet. Fail2ban's SSH jail is active; Ubuntu's automatic upgrade timer is present.
- Applied all available normal package updates, including new kernel dependencies, without removing packages. After the final reboot, the running kernel is `6.8.0-155-generic`; a fresh key-only administrative login, SSH settings, UFW and Fail2ban were verified again. `dpkg --audit` is clean, systemd reports no failed units, and no reboot remains pending. Updates are point-in-time status, not a guarantee about future package availability.
- Installed prerequisites include SQLite, CA certificates, curl, unzip and libatomic. No external database or paid service was added.
- Unprivileged service account `rpg-server` exists. Release directory: `/opt/rpg-clone/releases`; game state: `/var/lib/rpg-clone` (service-owned); backup directory: `/var/backups/rpg-clone` (root-only). Journald storage is limited to 200 MB on disk/64 MB runtime with seven-day retention.
- No game binary, game systemd service, application backup schedule or gameplay test is deployed yet. Creating a backup directory is not a tested database recovery process. The installed server has no pending reboot at this check.

PowerShell connection command from this computer (the explicit key exchange algorithm avoids a compatibility problem observed in the installed Windows SSH tools):

```powershell
ssh.exe -o KexAlgorithms=curve25519-sha256 -o IdentitiesOnly=yes `
  -o StrictHostKeyChecking=yes `
  -o "UserKnownHostsFile=$env:USERPROFILE/.ssh/rpg_clone_ovh_known_hosts" `
  -i "$env:USERPROFILE/.ssh/rpg_clone_ovh_deploy" ubuntu@135.148.16.173
```

Next implementation gate: install matching Unity Linux Dedicated Server build support, replace host-dependent runtime authority with actual server authority, package deterministic server data, deploy the real Linux build and validate remote player builds before claiming support for five humans and 10–15 bots. Use one VPS and local server-owned transactional persistence for the current budget. The Google Cloud design and prices retained later in this document are historical alternatives, not the current deployment plan.

The public product page describes daily backups, while the live configurator described weekly included backups. Use the final order's backup terms; do not assume daily coverage or consistent application/database recovery from a VM backup alone. Candidate resources still require real Linux-server and remote-client gameplay measurements.

The user owns the OVH account, sign-in/MFA and billing. The assistant can now configure the OS, services, deployments, logs and application backups through verified SSH access. Do not transmit account passwords, server passwords or private keys in chat. A provider-wide API token is unnecessary for ordinary setup inside the VPS; provider-level operations can use separate, scoped authorization if later needed. [OVH first connection](https://docs.us.ovhcloud.com/en/bare-metal-cloud/vps/starting-with-a-vps), [SSH key setup](https://docs.us.ovhcloud.com/en/bare-metal-cloud/dedicated-servers/create-use-authentication-keys-ssh-connections-ovhcloud-server)

## Scope and confidence

This is a static source audit plus the verified VPS preparation described above, not an implemented migration or a capacity certification. The working tree was clean when first inspected. No gameplay code, scenes or serialized assets have changed. This document is the only project change so far; VPS access and OS settings have been configured outside the repository.

Reviewed project instructions, package versions, build scenes, session lifecycle, custom Netcode messaging, player replication, combat authority, enemy simulation, rewards, party rules, local movement, character persistence, vendors, trainers, quest mutations, runtime item resolution, and representative editor tests. OVH delivery and SSH/OS setup have been checked. No Unity build, gameplay runtime test or remote multiplayer test has been performed. Existing online behavior has not been independently verified in this audit.

The project uses Unity **6000.4.10f1**, Netcode for GameObjects **2.13.0**, Multiplayer Services **1.1.8**, Authentication **3.6.1**, and Cloud Save **3.2.0**. Build settings currently enable `CharacterSelection` followed by `OrcishStarterValley`.

## Recommendation

The requested game is feasible: one persistent dedicated realm, initially five human connections and 10–15 server-controlled player characters. Every human client, including someone playing alone, connects to the same real server path.

Start with **one on-demand Linux x86-64 Compute Engine VM**, a Linux Unity Dedicated Server build, automatic process restart, a stable endpoint, server-owned saves, logs, monitoring, and backups. Use **e2-standard-2 (2 vCPU, 8 GiB)** as the first benchmark candidate. Trial **e2-medium (4 GiB, shared CPU)** after measuring sustained load. Do not infer capacity from the human player count: the existing enemies, terrain/collisions, navigation, abilities, serialization, backend, and bots all consume resources.

Retain Unity Authentication initially to preserve existing account identity. My preferred Google Cloud persistence option is a small server-only Firestore database behind an authenticated backend API. It supports transactional changes involving multiple characters, such as trades. An alternative is Unity Cloud Save Protected data plus a carefully designed settlement journal; keeping Unity services is compatible with running simulation on Google Cloud. Choose one authoritative save store before implementation; do not run two writable sources of truth.

Use Terraform for reviewable, repeatable infrastructure and deployment scripts for versioned builds. At this scale a systemd-managed Unity process is sufficient; containers are optional. Kubernetes, GKE/Agones, a fleet allocator, and a game traffic load balancer can wait until there are multiple realms/instances and a measured need. Agones is an eventual fleet option, not a mechanism for splitting one running world across machines automatically. [Google's Agones guidance](https://docs.cloud.google.com/kubernetes-engine/docs/how-to/isolate-agones-controller-gke)

Ordinary Cloud Run services are not the proposed UDP game host. Their ingress contract and lack of UDP support in ambient networking do not fit this Unity Transport deployment. An HTTP backend could be hosted separately later. [Cloud Run container contract](https://docs.cloud.google.com/run/docs/container-contract), [ambient networking limits](https://docs.cloud.google.com/run/docs/configuring/ambient-networking)

## Proposed initial topology

```mermaid
flowchart LR
    Humans[Up to 5 human game clients] -->|HTTPS: authenticated roster and join ticket| API[Small backend API]
    Humans -->|Unity Transport UDP: approved session| World[Linux Unity dedicated realm]
    Bots[10–15 server bot controllers] -->|Shared actor commands and validation| World
    API -->|Verify identity| Auth[Existing Unity Authentication]
    API -->|Server IAM| Saves[Firestore authoritative saves]
    World -->|Validated commits and checkpoints| API
    World --> Ops[Logs, metrics, health and backups]
```

The API and simulation can initially share the VM; long-lived Google or Unity credentials never belong in client builds. Firestore access uses the VM runtime identity, with narrowly scoped IAM and no direct client database access. Keep the database and VM close geographically. Do not write per-frame movement to Firestore; persist durable progression transactions and coalesced checkpoints. Firestore bills by operations, storage, and transfer and offers a limited free quota; backup features may cost extra. [Firestore pricing](https://cloud.google.com/firestore/pricing)

Use a small Linux boot/release disk, initially around 30 GiB subject to measured server build size. Store versioned releases and backups in a scoped Cloud Storage bucket. Expose only the configured UDP game port and HTTPS if the backend is on that VM; restrict administrative access through IAP/OS Login. Configure transport encryption/authentication supported by the installed Unity Transport version. Exchange long-lived identity tokens over HTTPS; issue short-lived, one-use, realm-bound connection tickets rather than sending reusable credentials over unprotected UDP.

A single VM is a sensible friends-and-family starting point, but it has maintenance and failure downtime. Automatic restart is not high availability. A future requirement for uninterrupted service needs a separately designed recovery/failover strategy.

## Budget estimate

Illustrative US list prices, using Iowa (`us-central1`), Linux, on-demand, USD, and 730 hours/month. Select the actual region using the players' locations and latency tests. Reprice the exact plan before creating anything; no promotional credits or commitments are assumed.

| Candidate | Compute/hour | Compute/month | Purpose |
| --- | ---: | ---: | --- |
| e2-medium, 4 GiB | $0.03350571 | $24.46 | Lower-cost trial after profiling |
| e2-standard-2, 8 GiB | $0.06701142 | $48.92 | Recommended initial benchmark |

These VM prices are from [Google's general-purpose pricing](https://cloud.google.com/products/compute/pricing/general-purpose). e2-medium exposes two vCPUs but supplies about one aggregate vCPU of sustained CPU allocation; temporary bursts are not sustained capacity. [Machine specifications](https://docs.cloud.google.com/compute/docs/general-purpose-machines#e2_machine_types)

An in-use external IPv4 address is approximately **$3.65/month** at $0.005/hour. Add disk, release/backup storage, database usage, logs, and internet egress. Standard Tier and Premium Tier have different routing and transfer prices; test latency and price the selected tier explicitly. [Network and IPv4 pricing](https://cloud.google.com/vpc/network-pricing)

For planning, allow roughly **$35–50/month on e2-medium** or **$60–80/month on e2-standard-2** for modest use, storage, and operations, before taxes and material transfer/service overages. These are estimates, not all-inclusive quotes or spending caps. UGS usage, domain registration, CI build minutes, a second test VM, and heavy outbound traffic can add cost.

Traffic matters more than five connections suggests. As an illustration, an average 20 KiB/s sent to each of five continuously connected clients is about **251 GiB/month** before protocol overhead. The 15 bots do not each need an external connection when simulated on the server, but updates about their activity add to traffic sent to humans. Measure actual traffic instead of using this illustration as a prediction.

Use project budgets/alerts, bounded instance counts, log retention limits, and a documented response to overspend. An alerts-only Google Cloud budget does **not** stop spending automatically. Evaluate any available spend-cap feature for the exact services rather than assuming it covers Compute Engine and all dependencies. [Budget behavior](https://docs.cloud.google.com/billing/docs/how-to/budgets)

## How access can work when deployment is authorized

There is no need to send an assistant a password, add an imaginary assistant email address to IAM, or paste a service-account JSON key into this chat. This local Codex session can use authenticated tools on this Windows computer.

1. **You own the Google account, billing relationship, and MFA.** Use a separate Google Cloud project for this game. You complete interactive sign-in, billing/payment steps, terms, and any organization-required approvals. I can prepare the commands and configure the technical resources once authorized.
2. **Install Google Cloud CLI and Terraform locally.** Neither command was found on PATH during this audit; that does not prove they are absent from every location. No installation was attempted.
3. **Sign in locally through the normal browser flow.** I can initiate `gcloud auth login`; you complete Google's authentication yourself. Credentials remain in the local CLI store and are not pasted into chat. CLI authentication and Terraform/client-library Application Default Credentials are distinct; configure the latter only when the chosen deployment tools need it. [Google CLI authentication](https://docs.cloud.google.com/sdk/docs/authenticate)
4. **Bootstrap a deployment identity scoped to the game project.** Prefer service-account impersonation with short-lived tokens. A trusted bootstrap identity creates the deployer, runtime service account, API enablement, and IAM grants. Then use the deployer for infrastructure operations. Token Creator on the deployer allows impersonation; it does not itself grant permission to create VMs, firewalls, databases, or IAM policies. Grant only the roles required by the final plan. [Impersonation setup and roles](https://docs.cloud.google.com/docs/authentication/use-service-account-impersonation)
5. **Separate deployment privileges from runtime privileges.** The running game can read its release objects, access its specific data/secrets, and write metrics/logs; it does not need to administer networks, billing, or project IAM. Infrastructure-state storage must also have restricted access. If Unity service credentials are needed, they stay server-side in a secret store.
6. **Approve a concrete first deployment plan and cost envelope.** I would prepare the resource list, Terraform plan, region, machine size, public ports, persistence approach, and estimated recurring cost before applying it. Your present request authorizes the audit, not resource creation.
7. **Revoke access when desired.** Remove the impersonation binding/project roles and revoke local logins/ADC as appropriate. The cloud service continues under its runtime identity; it does not depend on this chat remaining open. Local access lets an active agent session operate the project; it does not create a continuously working administrator.

Illustrative commands, **not executed**, after CLI installation and project/IAM bootstrap:

```powershell
gcloud auth login
gcloud config configurations create rpg-dedicated
gcloud config set project YOUR_GAME_PROJECT_ID
gcloud config set auth/impersonate_service_account YOUR_DEPLOYER_SERVICE_ACCOUNT
# Only if the selected Terraform/provider setup uses local ADC:
gcloud auth application-default login --impersonate-service-account YOUR_DEPLOYER_SERVICE_ACCOUNT
```

The Google login is the human step. Infrastructure definitions, VM setup, firewall rules, services, artifact upload, deployment, monitoring, restart handling, backups, rollback tooling, and much of the build-based validation can be performed from this workspace afterward. Unity Dashboard access may also be required for authentication environment settings, legacy save migration, access policies, and any retained UGS services. Access to Google Cloud alone does not grant access to Unity's cloud project.

## Source findings and required changes

Paths below are relative to the repository root. Line references describe the audited revision and will move as implementation changes. The proposed new components are design responsibilities, not files already present.

### 1. Replace host creation and join-code lifecycle — release blocker

**Evidence:** `Assets/_Project/Scripts/Runtime/Multiplayer/MMONetcodeSessionService.cs:14` sets `DefaultMaxPlayers = 6`; `StartHostAsync` creates a Multiplayer Services session with `WithRelayNetwork()`. `IsHost` at line 24 uses NGO `IsHost`. `MMOGameplaySessionService.cs:22` defines authority as hosting; lines 79 and 165 restore/start a hosted session on failed join or missing session. `CharacterSelection/MMOCharacterSelectionController.cs:1074` hosts a session whenever Enter World is used.

**Change:** Introduce explicit client/server runtime roles. A server bootstrap configures the listen address/port and calls NGO `StartServer()` without signing in as a human. A client authenticates, selects a realm/character, obtains approval, and calls `StartClient()` against its endpoint. `IsServer` governs simulation authority; host-player status must not be substituted everywhere mechanically. Define realm/session identifiers independently of Relay allocation codes.

Remove automatic client hosting and failed-join solo-host recovery. Failed connections show retry/service-unavailable behavior and never silently create another world. The five-human capacity limit belongs to authenticated admission control. Bot actor count is a separate setting.

**Acceptance:** The server runs with zero clients. A lone human is a real remote client. A sixth human is rejected with a useful explanation while bots remain active. A failed login/connection does not call host startup.

### 2. Make custom messaging recognize a server without a local client — release blocker

**Evidence:** `Multiplayer/MMONetcodeSharedSessionTransport.cs:74`, `:180`, `:213`, `:263`, `:293`, `:414`, `:488`, and other paths gate broadcasts, sender checks, resource correction, and disconnect cleanup on `IsHost`. A dedicated server is `IsServer == true` and `IsHost == false`, so these paths will not work unchanged.

**Change:** Review every host guard and local-client-ID assumption. Preserve one real NGO/Unity Transport path. Register message handlers during server/client startup, broadcast to actual connected clients, authenticate operations, and handle disconnects/late joins/reconnects correctly. Audit limits and exceptions for every client payload; the current JSON maximum is 2 MiB and does not itself provide per-user rate limits or bound aggregate work. Keep reliable transactions distinct from replaceable movement updates.

**Acceptance:** Two built clients on different networks see the same realm, enemies, players, casts, health, loot, and world objects; malformed/oversized/spam requests cannot crash or stall the server.

### 3. Move world replication off the local player — release blocker

**Evidence:** `Multiplayer/MMOSharedSessionReplicator.cs:18` requires a character identity and persistence agent. `Update()` at line 97 returns without `MMOCharacterSession.HasSelectedCharacter`; it then uses the globally selected character as `localCharacterId`. That same component processes combat/world requests and publishes enemies/world snapshots. `SpawnRemoteAvatar()` at line 277 clones `gameObject`, the local player's object, to create other players.

**Change:** Extract a realm-owned simulation/replication service with its own lifetime and participant registry. Spawn authoritative human and bot actors from verified prefab/content references without needing a local avatar. Keep client interpolation, nameplates, camera/input, HUD, and event presentation on clients. The server must have full inventories, quests, stats, cooldowns, and ability knowledge for every actor, rather than relying on presentation replicas.

`Multiplayer/MMORemotePlayerAvatar.cs:147` explicitly disables persistence, input, movement, camera, and the replication bridge on replicas. That is useful client presentation behavior but is not a complete server player implementation.

**Acceptance:** Combat, NPC updates, and replication continue when no human has a selected character locally on the server and after the first/last human disconnects. No fake host player is created to keep loops alive.

### 4. Add authenticated admission and bind characters to accounts — release blocker

**Evidence:** Client Unity Authentication exists, but the inspected game session service has no application-level connection-approval setup. `MMONetcodeSharedSessionTransport.cs:532` allows an initially unregistered connection to name a character and later remembers that association. That is a sender/character consistency check, not proof of account ownership.

**Change:** Verify the identity token server-side, including signature, issuer, expiry and intended project. Load character ownership from the authoritative store, bind the approved connection to account/character, reject duplicate or conflicting logins, validate protocol/content version, and enforce five-human admission. Use bounded pending-auth timeouts, rate limits and expiring single-use tickets. Identity validation is supported by Unity's JWKS-based token mechanism. [Unity client authentication and validation](https://docs.unity.com/en-us/services-web-apis/client-auth)

Never use account/character IDs or stats supplied in an initial participant snapshot as proof that the sender owns them. This is a code finding; the Unity Dashboard's deployed policies were not inspected.

### 5. Make progression and saves server-owned — release blocker

**Evidence:** `CharacterSelection/MMOCloudCharacterRosterRepository.cs:20` loads the current player's Cloud Save data; `:39` serializes and saves an entire roster from the client. `MMOCharacterPersistenceAgent.cs:212` captures local runtime state and writes it. `MMOSharedSessionReplicator.cs:627` applies XP/quest reward events to the local player, acknowledges them, and starts a client save at line 641. `MMOCharacterSaveData.cs` contains level/XP, inventory/equipment, currency, learned abilities, quests and location.

`MMOSharedSessionState.cs:190` accepts participant snapshots and copies their character data; the transport's runtime health/mana correction is helpful but does not make the entire client-authored character record trustworthy.

**Change:** Have the server load and mutate canonical characters and commit validated progression. Client notifications become views of committed outcomes. Persist idempotency/transaction identifiers, character versions, account ownership and single-active-character leases. Handle disconnect, crash, retry and restart recovery; acknowledgments must not be the only record of a reward. Allow separate client preferences such as key bindings without granting authority over inventory/XP.

For the preferred Firestore route, use transactions for currency/item transfers, unique normalized character names, and critical multi-character settlement. Transactions are atomic across participating documents. [Firestore transactions](https://docs.cloud.google.com/firestore/native/docs/manage-data/transactions)

For the UGS alternative, Protected Player Data permits player reads with server-only writes; default Player Data is client writable. Cross-player durable settlement still needs an explicit atomicity/recovery design. [Cloud Save access classes](https://docs.unity.com/en-us/cloud-save/concepts/player-data)

Plan an explicit, backed-up migration of existing rosters with schema versioning, validation and a cutover point. Old client-writable saves cannot establish that all historical values were earned legitimately. Decide whether to preserve a reviewed snapshot or start fresh. Never let legacy clients or later snapshot uploads overwrite the new canonical store. Test rollback against save-schema compatibility as well as executable version.

### 6. Move movement validation and remaining gameplay mutations to authority

**Evidence:** `Player/MMOPlayerMotor.cs:70` reads local input and moves the CharacterController. `MMOSharedSessionReplicator.cs:171` uploads position/rotation; `MMONetcodeSharedSessionTransport.cs:400` accepts runtime snapshots after sender/session checks and corrects health/mana. That path is not a demonstrated server-authoritative movement model.

`Quests/MMOQuestLog.cs:125` and `:141` mutate acceptance/completion and rewards. `Vendors/MMOVendorNpc.cs:104` buys against the supplied inventory/wallet; `UI/Hud/MMOVendorPresenter.cs:354` invokes it directly. `Trainers/MMOClassTrainerNpc.cs:107` spends currency and learns an ability, then updates an action bar. These responsibilities need explicit authoritative commands, not just replacement of the host connection.

**Change:** Reuse movement rules through an input/command abstraction for humans and bots. The server validates movement against time, speed, collision, teleports, roots/stuns and ability effects. Add client prediction/reconciliation where needed to preserve responsiveness. Route accept/complete quest, buy/sell/train, item/equipment/bag use, XP/skills, death/respawn and similar durable actions through server validation. A first movement prototype can expose gaps, but an internet-ready release should not trust arbitrary client positions or reward declarations.

Retain existing authoritative combat logic in `Combat/MMOSessionCombatAuthority.cs` and `Abilities/MMOAbilitySystem.cs`, but audit all effect types, targets, cooldown/resource use, auto-attacks and presentation notifications for the new runtime roles. Ensure animations/VFX never determine whether damage or movement occurs on a headless server.

### 7. Preserve loot, world state, and trade transaction guarantees

**Evidence:** `Enemies/MMOEnemyController.cs:98` gets enemy authority from hosting. Its death path awards XP/quest credit and produces corpses. `Loot/MMOPersonalLootService.cs` generates party-eligible personal loot. Existing `Inventory/MMOConsumableRewardAuthority.cs`, `PlayerInteraction/MMOPlayerInteractionAuthority.cs` and transport validation already provide useful authority/transaction foundations.

**Change:** Run enemy navigation/aggro/combat/respawn once on the server. Validate loot claims and atomically apply inventory plus depletion. Persist critical request/settlement results so retries after reconnection/restart cannot duplicate items or money. Preserve targeted owning-player results; a remote avatar is not a durable character record. Define which world changes survive a restart and which intentionally respawn/reset. Use synchronized ticks, sequence numbers or receiver-local time for transient replication; preserve `MULTIPLAYER_REMOTE_PARITY.md` requirements.

**Acceptance:** Two clients cannot consume the same personal entitlement twice; disconnect during trade/reward/loot cannot duplicate or erase a committed settlement; late join sees current consumed world state.

### 8. Separate realm population from parties — necessary for bots

**Evidence:** `Services/MMOPartyServices.cs:65` defaults party size to five. `GetCurrentParty()` constructs one party from session participants and prefers a host-authority participant as leader. Rewards consult that party. World population, party membership, human connections and host leadership are currently related more closely than the proposed realm requires.

**Change:** Store explicit party IDs/membership and leaders, independent of server authority. Support five humans plus 15 bots existing in the realm without implicitly becoming one party or taking the first five registry entries as the party. Decide whether bots are ambient adventurers, invited companions or both; define loot/XP eligibility, PvP, faction, names, despawn/respawn and persistent progress policies. Keep a five-member party limit if desired without using it as world capacity.

### 9. Replace host/join UI and world entry/exit

**Evidence:** `UI/Hud/MMOSocialWindowPresenter.cs:83` creates Host/Copy Join Code/Join controls. `CharacterSelection/MMOCharacterSelectionRedirector.cs:12` redirects a scene with no selected character to CharacterSelection. `MMOReturnToCharacterSelectionController.cs:39` saves the local character and changes scenes. The existing entry point is a character-selection client scene.

**Change:** Provide login/character selection/Enter World, realm availability/full/maintenance state, and reconnect/logout behavior. The server loads its world independently and never follows a human-selection redirect. On logout, detach/save only that actor; do not clear realm state or shut down the server. Scene loading and spawn readiness need a client/server handshake because the current NetworkManager disables built-in scene management when it creates itself.

### 10. Add a real Linux server build and validate packaged data

**Evidence:** No `StartServer()`, `ConnectionApproval`, `UNITY_SERVER`, `StandaloneBuildSubtarget`, or `BuildPlayer` setup was found in the searched project scripts/Tools. The active editor executable is under `D:/Unity/6000.4.10f1/Editor`; its PlaybackEngines directory contains WebGL and Windows standalone support, with no Linux support found there. `Inventory/MMOItemCatalog.cs:36` searches loaded runtime objects; ability resolution in the replicator also consults runtime persistence/player components.

**Change:** Install the matching Linux Dedicated Server build module, add reproducible server/client build entry points, role configuration and server bootstrap. Load all gameplay catalogs deterministically from packaged runtime references, with stable IDs and a version/hash check. Validate items, abilities, classes, quests, loot, navigation and collision without an editor asset database or a local player's UI. Headless optimization must retain required physics/NavMesh/animation-independent gameplay data.

Unity supports a Dedicated Server build subtarget; headless flags alone do not repair local-player dependencies. [Unity 6000.4 dedicated server build documentation](https://docs.unity3d.com/6000.4/Documentation/Manual/dedicated-server-build.html)

Run the same server binary for local integration tests and Google Cloud. Runtime roles may separate simulation from client presentation, but editor-only gameplay/networking substitutes remain prohibited. Preserve Force Text and `.gitattributes`; run `Tools/VerifyUnityGitSource.ps1` before/after any future scene or serialized-asset edit. If scenes change, open them in Unity, verify nonzero roots, inspect serialization/missing-GUID errors, and preserve scene meta GUIDs.

## Bot implementation proposal

Implement bots as **server-owned player actors** with identity, class/level, inventory, movement, health/mana, cooldowns, quest state and optional party membership. A behavior controller chooses intents such as patrol, travel, assist, attack, heal, use items, loot and interact. Those intents go through the shared authoritative actor command/validation services. Clients receive the same actor state and presentation events they receive for human players.

They do not need 15 Unity Authentication accounts, 15 virtual client slots, or 15 rendered clients. They are real gameplay entities owned by the server, not pretend connected humans or an alternative networking transport. This conforms to the project's parity rules provided they use the actual authoritative gameplay services. Label/admin-manage them distinctly, with deterministic identity and no access to human accounts.

Start with spawn/despawn, visible roaming/navigation, basic class combat and synchronized death/respawn. Then add companions/parties, healing, questing, equipment/loot and richer schedules. Autonomous adventurers comparable to mature private-server bot tools are a separate feature effort; merely spawning 15 actors will not provide that behavior.

Use an authenticated administrative command surface for bot count/behavior settings. Avoid public unauthenticated debug commands. A bot command can enter shared authority in-process; human requests arrive through the real network and reach those same services.

**Testing distinction:** Server bots exercise AI, simulation and replicated visibility. They do not prove authentication, packet handling, latency tolerance or capacity for 15 additional remote humans. A network load test uses separate real client builds and accounts/tickets; automated input may drive those clients, but transport and admission remain real.

## Recommended implementation sequence

1. **Baseline and design, before recurring cloud spend.** Record currently working gameplay with two real built clients, fix the desired persistence/identity boundary, define realm/party/bot behavior, and create acceptance cases. Preserve backups and identify the save migration policy.
2. **Create the smallest real dedicated slice locally.** Install server build support; launch a server with no human/local avatar; connect two Windows player builds through real Unity Transport; verify spawn/movement and basic combat. This validates the binary/OS contract before paying for an idle server.
3. **Provision an isolated Google Cloud test environment.** Review Terraform plan/costs and apply only when authorized. Configure a VM, limited ports, identities, release storage, persistence, process supervision, logs, budget alerts, and backup/restore. Avoid running simultaneous always-on staging and production unless needed and budgeted.
4. **Finish authority and persistence migration against that environment.** Move all player state, rewards, quests, vendors, training, loot/trade and movement validation to canonical services. Test each slice from actual player builds and remote networks; keep login and data migration reversible.
5. **Add bot behavior incrementally, then profile five humans + 15 bots.** Include ordinary world NPCs and concentrated combat, not just idle bots. Try e2-medium only after the recommended baseline is measured; resizing may require a planned restart.
6. **Run recovery/security/network acceptance and cut over.** Complete save backup/import verification, maintenance messaging, restart recovery, version compatibility, rollback rehearsal and remote play tests. Revoke unnecessary deployment permissions and record the operating runbook.

This refines the proposed environment-first approach: agree the environment contract early, prove a minimal dedicated build locally, then use the actual Google host throughout the remaining work. Buying the final server before a runnable build exists adds cost and cannot prove the code is compatible.

## Required acceptance evidence before inviting players

| Area | Required evidence |
| --- | --- |
| Headless parity | Normal Linux server build runs with zero selected character, no desktop/GPU, and zero clients; no editor fallback or fake peer keeps it alive. |
| Real networking | At least two separate built clients on independent networks join the cloud endpoint; one-player online sessions use the same path. |
| Capacity | Five human connections and 15 bot actors, plus normal world NPCs, perform sustained combat/navigation/interactions without growing queues or memory. |
| Replication | All clients agree on human/bot movement, cast lifecycle, VFX, damage/heal text, health/mana, deaths, respawns, world objects and loot depletion; late join/reconnect converges. |
| Progression | XP, skills, quest objectives/rewards, bags/inventory/equipment/currency, vendors/training and party eligibility are server-validated and survive restart exactly as committed. |
| Transactions | Duplicate/reordered/replayed commands and disconnect/crash during loot, trade and reward settlement cannot duplicate items or erase committed results. |
| Identity | Expired/invalid/wrong-project tokens, another account's character, duplicate login and incompatible builds are rejected; human/bot capacities are separate. |
| Network adversity | Exercise roughly 100–200 ms latency, jitter, packet loss and reconnect using real network impairment; do not compare timestamps from unrelated machine clocks. |
| Operations | Reboot/crash restores service; process liveness is distinct from gameplay readiness; backup restore and executable/data rollback are rehearsed. |
| Cost | Measure idle and busy egress, database operations, disk/log growth and compute; compare with the agreed budget and retention. |

Start with a candidate 20 Hz server simulation and measure it rather than assuming the current 20 Hz player upload is a server tick. Record CPU/main-thread time, p95/p99 tick duration, memory/GC, bytes per second per client, backend latency, queued/retried messages and persistence failures. Leave sustained headroom for bursts. Snapshot/change filtering and eventual interest management can reduce load; CPU family changes may help a single-thread bottleneck more than adding cores.

The inspected test files under `Assets/_Project/Scripts/Editor/Tests` provide useful component-level coverage, including presentation and authority rules, but do not establish cloud dedicated-server behavior. Add real-binary integration/acceptance coverage alongside focused tests for transaction and authority changes. No tests were run during this audit.

## Decisions needed when implementation starts

- Maximum monthly operating budget and whether 24/7 availability is required.
- Human players' regions and the latency target.
- Firestore-backed server saves versus protected UGS saves, and preserve/import versus reset for existing progress.
- Bot scope: ambient population, party companions, autonomous questing, persistence and economy participation.
- Desired party/PvP/loot rules and how bots count toward those rules.
- Acceptable maintenance/recovery downtime and checkpoint loss window for noncritical state.

These decisions do not block this audit. No deployment, authentication setup, code migration, Git staging, commit or push is authorized or performed by this document.
