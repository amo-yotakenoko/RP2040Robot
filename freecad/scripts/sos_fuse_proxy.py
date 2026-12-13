# Proxy module for a single parametric Part::FeaturePython that unions a
# PartDesign Body with the Curves "Sketch_On_Surface" solids.
#
# Install location: FreeCAD user Macro directory (which is on sys.path), so
# FreeCAD can re-import the proxy class when the document is reopened.
#   e.g. %APPDATA%\FreeCAD\v1-1\Macro\sos_fuse_proxy.py
#
# Object type : Part::FeaturePython
# Properties  : Base (App::PropertyLink) -> the PartDesign Body
#               Tool (App::PropertyLink) -> the Curves Sketch_On_Surface object
# Behaviour   : On recompute it rebuilds each Sketch_On_Surface solid from its
#               faces (repairs the inconsistent face orientation) and fuses it
#               with Base.Shape. Editing/recomputing Tool therefore updates the
#               result automatically.

import FreeCAD as App
import Part


class SOSFuseProxy:
    def __init__(self, obj):
        obj.Proxy = self

    def _rebuild(self, tool_shape):
        solids = []
        for s in tool_shape.Solids:
            try:
                solids.append(Part.Solid(Part.makeShell([f.copy() for f in s.Faces])))
            except Exception:
                pass
        return solids

    def execute(self, obj):
        base = getattr(obj, "Base", None)
        tool = getattr(obj, "Tool", None)
        if base is None or tool is None:
            return
        shape = base.Shape
        for s in self._rebuild(tool.Shape):
            shape = shape.fuse(s)
        shape = shape.removeSplitter()
        obj.Shape = shape

    def onChanged(self, obj, prop):
        pass

    def getSubObjects(self, obj=None):
        return ["Base", "Tool"]


def create(doc, name="Body_Fused"):
    existing = doc.getObject(name)
    if existing:
        doc.removeObject(name)
    obj = doc.addObject("Part::FeaturePython", name)
    obj.addProperty("App::PropertyLink", "Base", "Base", "Base body")
    obj.addProperty("App::PropertyLink", "Tool", "Base", "Tool (Sketch on surface)")
    SOSFuseProxy(obj)
    return obj
