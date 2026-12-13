# FreeCAD re-runnable script: union a PartDesign Body with the Curves
# "Sketch_On_Surface" solids as ONE parametric, editable history node.
#
# Target document : C:\Users\taken\3D Objects\CameraModels\l39-e\E_lenscap.FCStd
# Objects         : "Body"              (PartDesign::Body)
#                   "Sketch_On_Surface" (label Sketch_On_Surface001, Curves workbench)
# Result          : "Body_Fused" (Part::FeaturePython) with
#                     Base = Body
#                     Tool = Sketch_On_Surface
#                   Editing Sketch_On_Surface and recomputing updates Body_Fused.
# Units           : mm
# Expected        : one valid solid, volume ~= 4970.02 mm^3,
#                   BBox X[-25.5,25.5] Y[-25.41,25.41] Z[0,7.45]
#
# This script installs sos_fuse_proxy.py (from this folder) into the FreeCAD
# user Macro directory (which is on sys.path) so the proxy class survives a
# document reload, then creates/recreates the Body_Fused node.
#
# Non-destructive: it does NOT save the document; save manually in FreeCAD.

import os
import sys
import shutil
import importlib

import FreeCAD as App
import Part

path = r"C:\Users\taken\3D Objects\CameraModels\l39-e\E_lenscap.FCStd"

# --- install proxy module so its class is importable on reload ---------------
src_module = os.path.join(os.path.dirname(os.path.abspath(__file__)), "sos_fuse_proxy.py")
macro_dir = os.path.join(App.getUserAppDataDir(), "Macro")
if not os.path.isdir(macro_dir):
    os.makedirs(macro_dir)
shutil.copyfile(src_module, os.path.join(macro_dir, "sos_fuse_proxy.py"))
if macro_dir not in sys.path:
    sys.path.insert(0, macro_dir)
sys.modules.pop("sos_fuse_proxy", None)
import sos_fuse_proxy
importlib.reload(sos_fuse_proxy)

# --- open target document ----------------------------------------------------
doc = App.ActiveDocument
if doc is None or doc.FileName.replace("/", "\\").lower() != path.lower():
    doc = App.openDocument(path)
doc.recompute()

body = doc.getObject("Body")
sos = doc.getObject("Sketch_On_Surface")
if not body or not sos:
    raise RuntimeError("Body / Sketch_On_Surface not found in " + path)

obj = sos_fuse_proxy.create(doc, "Body_Fused")
obj.Label = "Body_Fused"
obj.Base = body
obj.Tool = sos
doc.recompute()

if not obj.Shape.isValid():
    raise RuntimeError("Body_Fused is invalid; aborting")

body.ViewObject.Visibility = False
sos.ViewObject.Visibility = False
obj.ViewObject.Visibility = True
doc.recompute()

print("Body_Fused: valid=%s solids=%d volume=%.3f mm^3"
      % (obj.Shape.isValid(), len(obj.Shape.Solids), obj.Shape.Volume))
print("Base=%s Tool=%s" % (obj.Base.Name, obj.Tool.Name))
print("BBox:", obj.Shape.BoundBox)
