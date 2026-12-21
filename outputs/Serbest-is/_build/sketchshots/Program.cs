// Capture the first profile sketch (before any feature) of existing parts: roll back before the first solid feature,
// open Sketch1 for editing (dimensions visible), orient Normal To, SaveBMP. Parts are opened read-only and closed without saving.
using System; using System.IO; using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P {
  [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
  struct RECT{ public int L,T,R,B; }
  static bool Shot(ModelDoc2 m,string f){ var v=(ModelView)m.ActiveView; RECT r; GetClientRect(new IntPtr(v.GetViewHWndx64()),out r); int w=r.R-r.L, h=r.B-r.T; Log($"  view {w}x{h}"); return m.SaveBMP(f,w,h); }
  static void Log(string s){ Console.WriteLine(DateTime.Now.ToString("HH:mm:ss ")+s); Console.Out.Flush(); }
  [STAThread] static int Main(string[] a){
    string outDir=a[0]; SldWorks sw=null; int bgApp=-1,bgCol=-1; double anim=-1; int shade=-1;
    try{
      sw=(SldWorks)Activator.CreateInstance(Type.GetTypeFromProgID("SldWorks.Application"));
      sw.Visible=true; sw.FrameState=(int)swWindowState_e.swWindowMaximized; sw.UserControl=false; Log("SW "+sw.RevisionNumber());
      bgApp=sw.GetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance);
      bgCol=sw.GetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground);
      sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance,(int)swColorsBackgroundAppearance_e.swColorsBackgroundAppearance_Plain);
      sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground,0xFFFFFF);
      anim=sw.GetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed); sw.SetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed,0); Log("anim was "+anim);
      shade=sw.GetUserPreferenceToggle((int)swUserPreferenceToggle_e.swShadedSketchContours)?1:0; sw.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swShadedSketchContours,false);
      for(int i=1;i<a.Length;i+=2){
        string path=a[i], name=a[i+1]; int e=0,w=0;
        var m=(ModelDoc2)sw.OpenDoc6(path,(int)swDocumentTypes_e.swDocPART,(int)(swOpenDocOptions_e.swOpenDocOptions_Silent|swOpenDocOptions_e.swOpenDocOptions_ReadOnly),"",ref e,ref w);
        if(m==null){ Log("OPEN FAIL "+path); continue; }
        m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewSketchRelations,0,false);
        // list tree + find first sketch and first solid feature that consumes it
        Feature f=(Feature)m.FirstFeature(); Feature firstSketch=null, firstSolid=null;
        while(f!=null){
          string t=f.GetTypeName2();
          if(t=="ProfileFeature"||t=="Extrusion"||t=="Boss"||t=="BossThin"||t=="Revolution"||t=="Cut"||t=="RefPlane"||t=="Chamfer"||t=="MirrorPattern") Log($"  {name} tree: {f.Name} [{t}]");
          if(firstSolid==null && (t=="Extrusion"||t=="Boss"||t=="Revolution"||t=="BossThin")){
            firstSolid=f; var sub=(Feature)f.GetFirstSubFeature(); if(sub!=null && sub.GetTypeName2()=="ProfileFeature") firstSketch=sub;
          }
          f=(Feature)f.GetNextFeature();
        }
        if(firstSketch==null){ Log("  no first sketch for "+name); sw.CloseDoc(m.GetTitle()); continue; }
        Log($"  first solid={firstSolid.Name} sketch={firstSketch.Name}");
        m.Extension.SelectByID2(firstSolid.Name,"BODYFEATURE",0,0,0,false,0,null,0);
        if(System.Environment.GetEnvironmentVariable("NO_ROLLBACK")!="1") m.FeatureManager.EditRollback((int)swMoveRollbackBarTo_e.swMoveRollbackBarToBeforeFeature, firstSolid.Name);
        m.ClearSelection2(true);
        var bl=(object[])((PartDoc)m).GetBodies2((int)swBodyType_e.swSolidBody,false); int hidden=0;
        if(bl!=null) foreach(var b in bl){ ((Body2)b).HideBody(true); hidden++; }
        Log("  hidden bodies="+hidden);
        firstSketch.Select2(false,0); m.EditSketch();
        m.ClearSelection2(true);
        firstSketch.Select2(false,0); m.ShowNamedView2("*Normal To",-1); m.ClearSelection2(true);
        m.GraphicsRedraw2(); System.Threading.Thread.Sleep(500); m.ViewZoomtofit2(); m.GraphicsRedraw2(); m.ViewZoomtofit2(); m.GraphicsRedraw2();
        var sk=(Sketch)firstSketch.GetSpecificFeature2();
        Log($"  {name} status={(swConstrainedStatus_e)sk.GetConstrainedStatus()} shot={Shot(m,Path.Combine(outDir,name+"_sketch.bmp"))}");
        m.SketchManager.InsertSketch(true);
        sw.CloseDoc(m.GetTitle());
      }
      return 0;
    } catch(Exception ex){ Log("ERR "+ex); return 1; }
    finally{
      if(sw!=null){ try{
        if(bgApp>=0){ sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance,bgApp);
          sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground,bgCol); }
        if(shade>=0) sw.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swShadedSketchContours,shade==1);
        if(anim>=0) sw.SetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed,anim);
        sw.CloseAllDocuments(true); sw.ExitApp(); }catch{} }
    }
  }
}
