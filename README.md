# ScaleDash

ScaleDash collects completed-car records from the Top and Lower Weighcomm ZM510 Statistics feeds. The Blazor Interactive Server app runs the collector and the three dashboard views on the same Windows PC. A trip appears after the indicator sends its completed-car record on BEGIN and SQL Server commits it.

## Run Phase 1 locally

Use a supported .NET 10 SDK and ASP.NET Core runtime with the current security servicing updates. Microsoft patches CVE-2026-136568 in ASP.NET Core and Microsoft.Extensions.Validation 10.0.16. [Microsoft security advisory](https://github.com/advisories/GHSA-rqwp-67g9-2w53)

1. Create a SQL Server database named `ScaleDash`. Publish `ScaleDatabase/ScaleDatabase.sqlproj` using Visual Studio with SSDT, or run the scripts in `ScaleDatabase/dbo/Tables` in this order: IndicatorFrames, IndicatorRecords, TramTrips, QueueObservations, ScaleWeighments. Then run the scripts in `ScaleDatabase/dbo/StoredProcedures`. If the tables already exist, publish the updated project or apply only the new procedures.
2. For development, use **Manage User Secrets** on the Blazor host project `ScaleDashboardDemo/ScaleDashboardDemo` and store the connection string under `ConnectionStrings:ScaleDatabase`. If you already stored it under a different `UserSecretsId`, keep that ID in the host project or re-enter the setting through **Manage User Secrets** after applying the patch. Leave both indicator hosts blank until the endpoints are commissioned.

   From the solution root in Git Bash or PowerShell:

   ```bash
   dotnet run --project ScaleDashboardDemo/ScaleDashboardDemo --launch-profile http
   ```

   To override an indicator host for a Git Bash session, run `export Telemetry__Stations__0__Host='top-indicator-hostname'`. In PowerShell use `$env:Telemetry__Stations__0__Host = 'top-indicator-hostname'`. Station index 0 is Top and index 1 is Lower. The default indicator port is 5. Keep the indicator ID stable across IP changes and give a replacement unit a new ID. Use a trusted SQL Server certificate for the encrypted connection.

3. Open `http://localhost:5259`. **Live operations** shows the latest committed trip per station, a timer since each station’s last recorded car end, hourly trip counts and recent per-trip charts. The KPI cards use the previous 60 minutes. The bar chart uses eight local clock hours, including the current partial hour. The KPI and bar chart station selector measures one cabin’s trips at a time. The live line graph compares only weight in kg for Top and Lower on the same time axis. **Trip history** filters by local dates and station. **Queue and wait** records manual counts and running/paused status, and shows a provisional estimate when the connection, recent trips and the queue observation are fresh.

Only the Blazor host is needed in operation. The separate `Dashboard.AApi` project is a local prototype. Phase 1 uses the indicator's reported passenger count and weight capacity. BEGIN is the recorded end of a car's counting period. Confirm its relationship to physical departure before using the provisional waiting-time estimate in operations. The Statistics feed has no individual weight events. Individual weight capture needs a separate documented feed or sample frames from the commissioned indicator.

## Test before the indicators are connected

Publish the same database project to a separate database called **ScaleDashDemo**. Keep both station hosts blank. Use a separate Git Bash window to point the app at the demo database and enable the simulator:

```bash
export ConnectionStrings__ScaleDatabase='Server=localhost;Database=ScaleDashDemo;Integrated Security=True;Encrypt=True'
export Telemetry__Simulation__Enabled=true
dotnet run --project ScaleDashboardDemo/ScaleDashboardDemo --no-restore --launch-profile http
```

Use your SQL Server instance name and connection options if they differ. The simulator creates random individual weighments every two seconds and finishes both cabins at the same recorded time every 20 seconds. The live table shows those weights immediately. Each completed simulated trip records the sum and count of its weighments, refreshes the charts, and resets the station timer. To try a different speed, set `Telemetry__Simulation__CycleSeconds` between 6 and 60. The app requires the demo database and blank hardware hosts while simulation is enabled. Close the demo Git Bash window when finished so production uses its normal configuration.

## Windows service and local access

Publish the Blazor host for Windows, register the published executable as the **ScaleDash** Windows Service with automatic startup, and provision the configuration for the service account. Interactive-shell environment variables only apply to processes launched from that shell. Grant the service account EXECUTE on the operational ScaleDash stored procedures. The simulation-only write procedure is for the demo account. The procedures and tables share the dbo owner, so the app login can use the procedures without direct table permissions. Use a deployment account to apply the SQL schema. Keep the PC awake during operating hours and check automatic restart and both station reconnects on the commissioned PC.

The dashboard accepts loopback traffic and same-origin browser sessions. Access is based on access to the local PC, with no individual dashboard accounts. The TCP feed is receive-only and carries unauthenticated plaintext, so use the designated equipment network and validate station IPs with Weighcomm. The app records bounded raw frames and logs malformed input, unknown record types, sequence gaps and indicator restarts. Completed trips missed during downtime cannot be replayed by the indicator.

Validate Top/Lower cycle matching with operations before pairing trips. Camera-based counts are a separate Phase 2 integration.
