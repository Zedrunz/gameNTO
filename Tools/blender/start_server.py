import addon_utils
import bpy

addon_utils.enable("blender_mcp", default_set=True)
try:
    bpy.ops.blendermcp.start_server()
    print("MCP server start requested")
except Exception as exc:
    print("MCP server start failed:", exc)
