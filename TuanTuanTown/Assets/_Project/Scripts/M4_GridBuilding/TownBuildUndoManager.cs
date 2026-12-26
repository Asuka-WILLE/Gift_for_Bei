using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Clean, self-contained build undo/redo history for M4_GridBuilding (owned by GridBuildingController).
    /// Supports building placement, road paint/erase, decor placement, and ground-brush strokes with a
    /// hard cap of <see cref="MaxHistoryDepth"/> entries per direction. All execution happens through
    /// GridBuildingController internal replay helpers under a replay guard so no action is re-recorded.
    /// </summary>
    public sealed class TownBuildUndoManager
    {
        public const int MaxHistoryDepth = 40;

        /// <summary>One ground-brush cell delta captured before a PaintGround stroke.</summary>
        public struct GroundCellDelta
        {
            public Vector2Int cell;
            public byte oldMat;
            public byte newMat;

            public GroundCellDelta(Vector2Int cell, byte oldMat, byte newMat)
            {
                this.cell = cell;
                this.oldMat = oldMat;
                this.newMat = newMat;
            }
        }

        private enum CommandKind
        {
            PlaceBuilding,
            PaintRoad,
            EraseRoad,
            PlaceDecor,
            PaintGround
        }

        private sealed class Command
        {
            public CommandKind kind;
            public string label;
            // PlaceBuilding / PlaceDecor identity
            public string entityId;
            public int targetInstanceId;
            public int level;
            public int variant;
            public int rotationSteps;
            public bool startUnderConstruction;
            public bool chargedEconomy;
            // Road commands
            public string previousStyleId;
            public string newStyleId;
            // Ground commands
            public List<GroundCellDelta> deltas;
            public Vector2Int cell;
        }

        private readonly GridBuildingController _controller;
        private readonly List<Command> _undo = new List<Command>(MaxHistoryDepth);
        private readonly List<Command> _redo = new List<Command>(16);

        public TownBuildUndoManager(GridBuildingController controller)
        {
            _controller = controller;
        }

        public event Action HistoryChanged;

        public int UndoCount => _undo.Count;
        public int RedoCount => _redo.Count;
        public bool CanUndo => _undo.Count > 0;
        public bool CanRedo => _redo.Count > 0;

        public string NextUndoLabel => _undo.Count > 0 ? _undo[_undo.Count - 1].label : string.Empty;
        public string NextRedoLabel => _redo.Count > 0 ? _redo[_redo.Count - 1].label : string.Empty;

        public void Clear()
        {
            if (_undo.Count == 0 && _redo.Count == 0) return;
            _undo.Clear();
            _redo.Clear();
            HistoryChanged?.Invoke();
        }

        // -------------------------------------------------------------------
        // Recording (called by GridBuildingController only under its guard)
        // -------------------------------------------------------------------
        internal void RecordPlaceBuilding(string buildingId, int instanceId, int level, int variant, Vector2Int origin,
            int rotationSteps, bool startUnderConstruction, bool chargedEconomy, string displayName)
        {
            Push(new Command
            {
                kind = CommandKind.PlaceBuilding,
                label = "建造 " + FallbackName(displayName, buildingId),
                entityId = buildingId,
                targetInstanceId = instanceId,
                level = level,
                variant = variant,
                rotationSteps = rotationSteps,
                startUnderConstruction = startUnderConstruction,
                chargedEconomy = chargedEconomy,
                cell = origin
            });
        }

        internal void RecordPaintRoad(Vector2Int cell, string previousStyleId, string newStyleId)
        {
            Push(new Command
            {
                kind = CommandKind.PaintRoad,
                label = "铺设道路",
                cell = cell,
                previousStyleId = previousStyleId,
                newStyleId = newStyleId
            });
        }

        internal void RecordEraseRoad(Vector2Int cell, string previousStyleId)
        {
            Push(new Command
            {
                kind = CommandKind.EraseRoad,
                label = "拆除道路",
                cell = cell,
                previousStyleId = previousStyleId
            });
        }

        internal void RecordPlaceDecor(string decorId, Vector2Int subOrigin, int rotationSteps, string displayName)
        {
            Push(new Command
            {
                kind = CommandKind.PlaceDecor,
                label = "布置装饰 " + FallbackName(displayName, decorId),
                entityId = decorId,
                rotationSteps = rotationSteps,
                cell = subOrigin
            });
        }

        internal void RecordPaintGround(List<GroundCellDelta> deltas, string groundName)
        {
            if (deltas == null || deltas.Count == 0) return;
            Push(new Command
            {
                kind = CommandKind.PaintGround,
                label = "涂抹地表 " + FallbackName(groundName, "地面"),
                deltas = deltas
            });
        }

        private void Push(Command command)
        {
            _redo.Clear();
            _undo.Add(command);
            if (_undo.Count > MaxHistoryDepth) _undo.RemoveAt(0);
            HistoryChanged?.Invoke();
        }

        private static string FallbackName(string displayName, string fallbackId)
            => string.IsNullOrEmpty(displayName) ? fallbackId : displayName;

        // -------------------------------------------------------------------
        // Public undo / redo API
        // -------------------------------------------------------------------
        public bool TryUndo(out string label)
        {
            label = null;
            while (_undo.Count > 0)
            {
                var command = _undo[_undo.Count - 1];
                _undo.RemoveAt(_undo.Count - 1);
                if (RunUnderReplay(() => ExecuteUndo(command)))
                {
                    _redo.Add(command);
                    label = command.label;
                    HistoryChanged?.Invoke();
                    return true;
                }
            }
            HistoryChanged?.Invoke();
            return false;
        }

        public bool TryRedo(out string label)
        {
            label = null;
            if (_redo.Count == 0) return false;
            var command = _redo[_redo.Count - 1];
            if (!RunUnderReplay(() => ExecuteRedo(command)))
            {
                _redo.RemoveAt(_redo.Count - 1);
                HistoryChanged?.Invoke();
                return false;
            }
            _redo.RemoveAt(_redo.Count - 1);
            _undo.Add(command);
            label = command.label;
            HistoryChanged?.Invoke();
            return true;
        }

        private bool RunUnderReplay(Func<bool> action)
        {
            if (_controller == null) return false;
            _controller.IsReplayingHistory = true;
            try
            {
                return action();
            }
            finally
            {
                _controller.IsReplayingHistory = false;
            }
        }

        private bool ExecuteUndo(Command command)
        {
            switch (command.kind)
            {
                case CommandKind.PlaceBuilding:
                    return _controller.RemoveBuildingForUndo(command.cell, command.entityId,
                        command.targetInstanceId, command.chargedEconomy, command.level);

                case CommandKind.PaintRoad:
                    if (string.IsNullOrEmpty(command.previousStyleId))
                        return _controller.TryEraseRoad(command.cell);
                    return _controller.TryPaintRoad(command.cell, command.previousStyleId, out _);

                case CommandKind.EraseRoad:
                    if (string.IsNullOrEmpty(command.previousStyleId)) return false;
                    return _controller.TryPaintRoad(command.cell, command.previousStyleId, out _);

                case CommandKind.PlaceDecor:
                    return _controller.RemoveDecorForUndo(command.cell, command.entityId);

                case CommandKind.PaintGround:
                    _controller.ApplyGroundCellsForHistory(command.deltas, useNewValue: false);
                    return true;

                default:
                    return false;
            }
        }

        private bool ExecuteRedo(Command command)
        {
            switch (command.kind)
            {
                case CommandKind.PlaceBuilding:
                    if (!_controller.ReplayPlaceBuilding(command.entityId, command.level, command.variant,
                        command.cell, command.rotationSteps, command.startUnderConstruction, command.chargedEconomy, out int newId))
                        return false;
                    command.targetInstanceId = newId;
                    return true;

                case CommandKind.PaintRoad:
                    if (string.IsNullOrEmpty(command.newStyleId)) return false;
                    return _controller.TryPaintRoad(command.cell, command.newStyleId, out _);

                case CommandKind.EraseRoad:
                    return _controller.TryEraseRoad(command.cell);

                case CommandKind.PlaceDecor:
                    return _controller.TryPlaceDecor(command.entityId, command.cell, command.rotationSteps,
                        out _, out _);

                case CommandKind.PaintGround:
                    _controller.ApplyGroundCellsForHistory(command.deltas, useNewValue: true);
                    return true;

                default:
                    return false;
            }
        }
    }
}
