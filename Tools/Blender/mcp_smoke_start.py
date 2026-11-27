"""Starts the Blender MCP server inside a GUI Blender (localhost only) for the read-only smoke test."""
import bpy

def _start():
    try:
        bpy.ops.preferences.addon_enable(module="blender_mcp")
        bpy.ops.blendermcp.start_server()
        print("DEADZONE: MCP server start requested")
    except Exception as exc:  # report, never crash Blender
        print("DEADZONE: MCP start failed:", exc)
    return None

bpy.app.timers.register(_start, first_interval=2.0)
