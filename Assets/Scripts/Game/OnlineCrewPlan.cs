using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public sealed class OnlineCrewPlan
{
    public int role;
    public OnlinePlanAction[] actions;

    public static OnlineCrewPlan Capture(Character character, HeistWorld world) => new OnlineCrewPlan
    {
        role = (int)character.Role,
        actions = character.Plan.Select(command => OnlinePlanAction.Capture(command, world)).ToArray()
    };

    public bool TryDecode(HeistWorld world, out List<Command> plan)
    {
        plan = new List<Command>();
        if (actions == null || actions.Length > 96) return false;
        foreach (OnlinePlanAction action in actions)
        {
            Command command = action?.Decode(world);
            if (command == null) return false;
            plan.Add(command);
        }
        return true;
    }
}

[Serializable]
public sealed class OnlinePlanAction
{
    public int kind, x, y;
    public float seconds;
    public string code;

    enum Kind { Move, Wait, Camera, Pickup, Safe, Door, Terminal, Laser, Distract, Panel }

    public static OnlinePlanAction Capture(Command command, HeistWorld world) => command switch
    {
        MoveCommand move => At(Kind.Move, move.Target),
        WaitCommand wait => new OnlinePlanAction { kind = (int)Kind.Wait, seconds = wait.Seconds },
        DisableCameraCommand camera => At(Kind.Camera, camera.Camera.Cell, camera.Seconds),
        PickupCommand => At(Kind.Pickup, default),
        SafeCommand safe => new OnlinePlanAction { kind = (int)Kind.Safe, code = safe.Code },
        OpenDoorCommand door => At(Kind.Door, door.Door.Cell),
        TerminalCommand terminal => At(Kind.Terminal, terminal.Terminal),
        LaserOffCommand laser => At(Kind.Laser, laser.Laser.Cell),
        DistractCommand distract => new OnlinePlanAction { kind = (int)Kind.Distract, x = world.Guards.IndexOf(distract.Guard) },
        PressPanelCommand panel => At(Kind.Panel, panel.Panel),
        _ => throw new ArgumentException("Unsupported heist command " + command.GetType().Name)
    };

    static OnlinePlanAction At(Kind kind, Vector2Int cell, float seconds = 0) =>
        new OnlinePlanAction { kind = (int)kind, x = cell.x, y = cell.y, seconds = seconds };

    public Command Decode(HeistWorld world)
    {
        var cell = new Vector2Int(x, y);
        switch ((Kind)kind)
        {
            case Kind.Move:
                return world.Map.IsWalkable(cell) ? new MoveCommand(cell) : null;
            case Kind.Wait:
                return seconds > 0 && seconds <= 300 ? new WaitCommand(seconds) : null;
            case Kind.Camera:
                var camera = world.Cameras.Find(target => target.Cell == cell);
                return camera != null && seconds > 0 && seconds <= 60
                    ? new DisableCameraCommand(camera, seconds) : null;
            case Kind.Pickup:
                return new PickupCommand();
            case Kind.Safe:
                return world.Safe != null && (code == null || code.Length <= 16) ? new SafeCommand(code) : null;
            case Kind.Door:
                var door = world.Doors.Find(target => target.Cell == cell && target.Kind != DoorKind.Laser);
                return door == null ? null : new OpenDoorCommand(door);
            case Kind.Terminal:
                return world.Terminals.Contains(cell) ? new TerminalCommand(cell) : null;
            case Kind.Laser:
                var laser = world.Doors.Find(target => target.Cell == cell && target.Kind == DoorKind.Laser);
                return laser == null ? null : new LaserOffCommand(laser);
            case Kind.Distract:
                return x >= 0 && x < world.Guards.Count ? new DistractCommand(world.Guards[x]) : null;
            case Kind.Panel:
                return world.Panels.Contains(cell) ? new PressPanelCommand(cell) : null;
            default:
                return null;
        }
    }
}
