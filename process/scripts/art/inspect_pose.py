import bpy
from math import degrees
bpy.ops.wm.open_mainfile(filepath=r"D:\bl\end2.blend")
arm=bpy.data.objects.get('娜娜莉1.0_arm')
print('ARM', arm)
if arm:
    for pb in arm.pose.bones:
        r=pb.rotation_quaternion
        if abs(r.w-1)>1e-4 or abs(r.x)>1e-4 or abs(r.y)>1e-4 or abs(r.z)>1e-4:
            print('POSE', pb.name, 'quat', tuple(round(v,4) for v in r), 'euler', tuple(round(degrees(v),2) for v in r.to_euler()))
