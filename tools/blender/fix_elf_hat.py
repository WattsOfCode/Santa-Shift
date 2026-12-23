"""
Fastens the bottom of the elf's hat to its head and moves the hat's joint up to where it starts to flop, so no gap opens between the
hat and its brim when it sways. Changes only that in elf.blend (hand edits are kept); safe to run again. Then: export.ps1 elf

    blender --background source-assets/blender/elf.blend --python fix_elf_hat.py
"""
import bpy

FASTENED = ("Hat.0", "Hat patch")  # sit in the brim
JOINT, TIP = (0, 0.02, 0.97), (0, 0.17, 1.06)  # make_models.py: path[1], in the middle of "Hat joint.1", so turning it opens nothing

arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
for name in FASTENED:
    ob = bpy.data.objects[name]
    ob.vertex_groups.clear()
    ob.vertex_groups.new(name="head").add(list(range(len(ob.data.vertices))), 1.0, "REPLACE")
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")
bone = arm.data.edit_bones["hat"]
bone.head, bone.tail = JOINT, TIP
bone.align_roll((0, 0, 1))
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.wm.save_mainfile()
print("RESULT hat fastened to the head")
