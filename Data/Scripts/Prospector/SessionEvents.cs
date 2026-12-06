using Digi.NetworkProtobufProspector;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using System.Collections.Generic;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.ModAPI;

namespace Prospector2
{
    public partial class Session : MySessionComponentBase
    {
        public void Filter(List<long> invalid)
        {
            filterInvalidIDs = new HashSet<long>(invalid);
            var removed = 0;
            var purgeList = new List<MyVoxelBase>();
            foreach (var objRoid in voxelScans.Dictionary.Keys)
            { 
                if (invalid.Contains(objRoid.EntityId))
                {
                    removed++;
                    purgeList.Add(objRoid);
                }            
            }
            foreach (var purgeRoid in purgeList)
                voxelScans.Dictionary.Remove(purgeRoid);

            Log.Line($"Received {invalid.Count} invalid asteroid IDs from AsteroidFilterAPI.  Removed {removed} active scans");
        }
        private void OnEntityCreate(MyEntity entity)
        {
            if(entity is MyVoxelBase)
            {
                if (entity is MyPlanet)
                {
                    var planet = entity as MyPlanet;
                    planetMap.Add(planet);
                    planet.OnMarkForClose += Planet_OnMarkForClose;
                   
                }
                else
                {
                    var roid = entity as MyVoxelBase;
                    if (roid.BoulderInfo != null || roid.MarkedForClose || roid.Closed)
                        return;

                    roid.OnMarkForClose += Roid_OnMarkForClose;
                    entity.AddedToScene += addToStart => newRoids.TryAdd(roid, 0);
                }
            }
            else if (entity is IMyOreDetector && !controlInit)
            {
                controlInit = true;
                MyAPIGateway.Utilities.InvokeOnGameThread(() => CreateTerminalControls<IMyOreDetector>());
            }
        }

        private void Planet_OnMarkForClose(MyEntity obj)
        {
            var planet = obj as MyPlanet;
            planet.OnMarkForClose -= Planet_OnMarkForClose;
            planetMap.Remove(planet);
        }

        private void Roid_OnMarkForClose(MyEntity obj)
        {
            var roid = obj as MyVoxelBase;
            roid.OnMarkForClose -= Roid_OnMarkForClose;

            //If it was never pulled into the actively scanned list but exited sync
            byte val;
            newRoids.TryRemove(roid, out val);

            //If it was actively tracked, update storage and pull from active tracking
            if (voxelScans.Dictionary.ContainsKey(roid))
            {
                var scan = voxelScans.Dictionary[roid];
                if (voxelScanMemory.scans.Dictionary.ContainsKey(roid.EntityId))
                    voxelScanMemory.scans.Dictionary[roid.EntityId] = scan;
                else
                    voxelScanMemory.scans.Dictionary.Add(roid.EntityId, scan);
                voxelScans.Dictionary.Remove(roid);
            }
        }

        private void Detector_OnMarkForClose(IMyEntity obj)
        {
            var scanner = obj as IMyOreDetector;
            scanner.OnMarkForClose -= Detector_OnMarkForClose;
            SaveScans(false);
            voxelScans.Dictionary.Clear();
            HudCycleVisibility(false);
            expandedMode = false;
            currentScanner = null;
            currentScannerActive = false;
            currentScannerConfig = null;
            if (hudAPI != null && hudAPI.Heartbeat)
            {
                scanRing.Visible = false;
                scanRing2.Visible = false;
            }
        }

        private void GridChange(VRage.Game.ModAPI.Interfaces.IMyControllableEntity previousEnt, VRage.Game.ModAPI.Interfaces.IMyControllableEntity newEnt)
        {
            var newBlock = newEnt as IMyCubeBlock;
            var newGrid = newBlock?.CubeGrid;
            var oldBlock = previousEnt as IMyCubeBlock;
            var oldGrid = oldBlock?.CubeGrid;
            var clear = false;
            if (newEnt is IMyCharacter)
            {
                controlledGrid = null;
                clear = true;
            }
            else if (newGrid != null)
            {
                controlledGrid = (MyCubeGrid)newGrid;
                if(newGrid != oldGrid)
                    clear = true;
            }
            if (clear)
            {
                SaveScans(false);
                voxelScans.Dictionary.Clear();
                HudCycleVisibility(false);
                expandedMode = false;
                if (hudObjectsRegistered && hudAPI.Heartbeat)
                {
                    scanRing.Visible = false;
                    scanRing2.Visible = false;
                }
                if (currentScanner != null)
                    currentScanner.OnMarkForClose -= Detector_OnMarkForClose;
                currentScanner = null;
                currentScannerActive = false;
                currentScannerConfig = null;
            }
            UpdateLists();
        }

        private void PlayerConnected(long id)
        {
            var steamId = MyAPIGateway.Players.TryGetSteamId(id);
            if (server && client && id == Session.Player.IdentityId)
                return;
            Networking.SendToPlayer(new PacketSettings(serverList, oreTagMapCustom, serverName), steamId);
            Log.Line($"{modName} Player connected, settings sent to {steamId}");
        }
        private void OreDetector_IsWorkingChanged(IMyCubeBlock obj)
        {
            var detector = (IMyOreDetector)obj;
            if (!detector.IsWorking || !detector.Enabled)
            {
                expandedMode = false;
                HudCycleVisibility(expandedMode);
                if (hudObjectsRegistered && hudAPI.Heartbeat)
                {
                    scanRing.Visible = false;
                    scanRing2.Visible = false;
                }
                currentScannerActive = false;
            }
        }
    }
}
