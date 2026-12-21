// Sİ 9 variant 8 (scheme 8): stepped round bar for tension/compression, 3 separate bodies (Merge result off).
// Instructor sequence: Sketch1 (circle, Front Plane) -> Boss-Extrude1; sketch on the end face -> Boss-Extrude2 (no merge); same -> Boss-Extrude3.
// usage: si8.exe <outDir> <shotDir>
using System; using System.IO; using System.Linq; using System.Collections.Generic;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;

class B {
  [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
  struct RECT{ public int L,T,R,B; }
  static SldWorks sw; static ModelDoc2 m; static SketchManager sk;
  const double MM=0.001;
  static void Log(string s){ Console.WriteLine(DateTime.Now.ToString("HH:mm:ss ")+s); Console.Out.Flush(); }
  static bool Bmp(string f){ var v=(ModelView)m.ActiveView; RECT r; GetClientRect(new IntPtr(v.GetViewHWndx64()),out r); return m.SaveBMP(f,r.R-r.L,r.B-r.T); }
  static void Sel(object e,bool app=true){ bool ok = e is SketchPoint p ? p.Select4(app,null) : ((SketchSegment)e).Select4(app,null); if(!ok) Log("  !select failed"); }
  static void SelOrigin(){ if(!m.Extension.SelectByID2("Point1@Origin","EXTSKETCHPOINT",0,0,0,true,0,null,0)) Log("  !origin select failed"); }
  static string St()=> ((swConstrainedStatus_e)((Sketch)sk.ActiveSketch).GetConstrainedStatus()).ToString();
  static void Rel(string c, params object[] e){ m.ClearSelection2(true); foreach(var x in e){ if(x is string s && s=="ORIGIN") SelOrigin(); else Sel(x);} m.SketchAddConstraints(c); m.ClearSelection2(true); if(St()=="swOverConstrained") Log("  OVER after "+c); }
  static void Dim(object d,double v,string tag){ var dd=d as DisplayDimension; if(dd==null){ Log("  !dimension null "+tag); return; } ((Dimension)dd.GetDimension2(0)).SetSystemValue3(v,(int)swSetValueInConfiguration_e.swSetValue_InThisConfiguration,null); m.ClearSelection2(true); if(St()=="swOverConstrained") Log("  OVER after dim "+tag); }
  static SketchPoint P0(SketchSegment s)=>(SketchPoint)((SketchLine)s).GetStartPoint2();
  static SketchPoint P1(SketchSegment s)=>(SketchPoint)((SketchLine)s).GetEndPoint2();
  static SketchSegment L(double[] a,double[] b)=>(SketchSegment)sk.CreateLine(a[0]*MM,a[1]*MM,a[2]*MM,b[0]*MM,b[1]*MM,b[2]*MM);
  static void Shot(string file,string view){ m.ShowNamedView2(view,-1); m.ViewZoomtofit2(); m.GraphicsRedraw2(); Log("  shot "+Path.GetFileName(file)+" "+Bmp(file)); }

  static int bgApp=-1,bgCol=-1; static bool inputDim=false; static double anim=-1;
  static void Start(){
    if(System.Diagnostics.Process.GetProcessesByName("SLDWORKS").Length>0) throw new Exception("SOLIDWORKS is already running - close it first");
    sw=(SldWorks)Activator.CreateInstance(Type.GetTypeFromProgID("SldWorks.Application"));
    sw.Visible=true; sw.FrameState=(int)swWindowState_e.swWindowMaximized; sw.UserControl=false;
    Log("Start SW rev "+sw.RevisionNumber());
    inputDim=sw.GetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate); sw.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate,false);
    bgApp=sw.GetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance);
    bgCol=sw.GetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground);
    sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance,(int)swColorsBackgroundAppearance_e.swColorsBackgroundAppearance_Plain);
    sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground,0xFFFFFF);
    anim=sw.GetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed); sw.SetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed,0);
  }
  static void Stop(){ if(sw==null) return; try{
      sw.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate,inputDim);
      if(bgApp>=0){ sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance,bgApp); sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground,bgCol); }
      if(anim>=0) sw.SetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed,anim);
      sw.CloseAllDocuments(true); sw.ExitApp(); }catch{} }

  [STAThread] static int Main(string[] a){
    try{ Start(); return Build(a[0],a[1]); }
    catch(Exception ex){ Log("ERR "+ex); return 1; }
    finally{ Stop(); }
  }

  // variant 8: F1 = 7 cm2 on a + b, F2 = 10 cm2 on c (fixed end); R from F = pi R^2, rounded to 0.1 mm like the instructor
  const double La=400, Lb=300, Lc=600;
  static readonly double R1=Math.Round(Math.Sqrt(700/Math.PI),1), R2=Math.Round(Math.Sqrt(1000/Math.PI),1);

  static Feature Extrude(double len,bool merge,string tag){
    var f=m.FeatureManager.FeatureExtrusion3(true,false,false,(int)swEndConditions_e.swEndCondBlind,0,len*MM,0,false,false,false,false,0,0,false,false,false,false,merge,true,true,0,0,false);
    Log($"{tag}: {(f!=null?f.Name:"FAILED")} L={len} merge={merge}"); return f; }

  static void Circle(double d,string tag){
    var c=(SketchSegment)sk.CreateCircleByRadius(0,0,0,d/2*MM);
    var cp=(SketchPoint)((SketchArc)c).GetCenterPoint2();
    Rel("sgCOINCIDENT",cp,"ORIGIN");
    m.ClearSelection2(true); c.Select4(false,null);
    var dd=(DisplayDimension)m.AddDimension2(d*0.45*MM,d*0.75*MM,0);
    if(dd!=null) ((Dimension)dd.GetDimension2(0)).SetSystemValue3(d*MM,(int)swSetValueInConfiguration_e.swSetValue_InThisConfiguration,null);
    m.ClearSelection2(true);
    Log($"  {tag}: circle D={d:F1} status={St()}"); }

  static Face2 EndFace(double z){
    foreach(Body2 b in (object[])((PartDoc)m).GetBodies2((int)swBodyType_e.swSolidBody,false))
      foreach(Face2 f in (object[])b.GetFaces()){ var su=(Surface)f.GetSurface(); if(!su.IsPlane()) continue; var pp=(double[])su.PlaneParams;
        var bx=(double[])f.GetBox(); if(Math.Abs(pp[2])>0.99 && Math.Abs(bx[2]-z*MM)<1e-6 && Math.Abs(bx[5]-z*MM)<1e-6 && pp[2]>0) return f; }
    foreach(Body2 b in (object[])((PartDoc)m).GetBodies2((int)swBodyType_e.swSolidBody,false))
      foreach(Face2 f in (object[])b.GetFaces()){ var su=(Surface)f.GetSurface(); if(!su.IsPlane()) continue; var bx=(double[])f.GetBox(); if(Math.Abs(bx[2]-z*MM)<1e-6 && Math.Abs(bx[5]-z*MM)<1e-6) return f; }
    return null; }

  static int Build(string outDir,string shotDir){
    outDir=Path.GetFullPath(outDir); shotDir=Path.GetFullPath(shotDir); Directory.CreateDirectory(outDir); Directory.CreateDirectory(shotDir);
    bool ok=true; int er=0,wr=0; string name="Part_SI9_v001", sldprt=Path.Combine(outDir,name+".SLDPRT"), step=Path.Combine(outDir,name+".STEP");
    Log($"R1={R1} (D={2*R1}) R2={R2} (D={2*R2})");
    string tpl=sw.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplatePart);
    if(string.IsNullOrEmpty(tpl)||!File.Exists(tpl)) tpl=sw.GetDocumentTemplate((int)swDocumentTypes_e.swDocPART,"",0,0,0);
    m=(ModelDoc2)sw.NewDocument(tpl,0,0,0); sk=m.SketchManager;
    m.Extension.SetUserPreferenceInteger((int)swUserPreferenceIntegerValue_e.swUnitSystem,0,(int)swUnitSystem_e.swUnitSystem_MMGS);
    m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewSketchRelations,0,false);

    // 3-4) Sketch1 on Front Plane: circle D2 (F2 = 10 cm2), centre on the origin
    m.Extension.SelectByID2("Front Plane","PLANE",0,0,0,false,0,null,0); sk.InsertSketch(true); sk.AddToDB=true;
    Circle(2*R2,"Sketch1"); if(St()!="swFullyConstrained") ok=false;
    m.ShowNamedView2("*Front",-1); m.ViewZoomtofit2(); m.ViewZoomout(); m.GraphicsRedraw2(); Log("  shot si9_sketch1 "+Bmp(Path.Combine(shotDir,"si9_sketch1.bmp")));
    sk.AddToDB=false;
    // 5-6) Boss-Extrude1, length c (F2 part at the fixed end)
    if(Extrude(Lc,true,"Boss-Extrude1")==null) return 3;
    ((ModelView)m.ActiveView).DisplayMode=(int)swViewDisplayMode_e.swViewDisplayMode_ShadedWithEdges;
    Shot(Path.Combine(shotDir,"si9_step1.bmp"),"*Isometric");
    // 7-12) sketch on the end face, circle D1 (F1 = 7 cm2), Boss-Extrude2 length b / Boss-Extrude3 length a, Merge result OFF
    double z=Lc; var lens=new[]{Lb,La}; int k=2;
    foreach(var len in lens){
      var f=EndFace(z); if(f==null){ Log("end face not found at z="+z); return 3; }
      m.ClearSelection2(true); ((Entity)f).Select4(false,null); sk.InsertSketch(true); sk.AddToDB=true;
      Circle(2*R1,"Sketch"+k); if(St()!="swFullyConstrained") ok=false;
      if(k==2){ m.ShowNamedView2("*Front",-1); m.ViewZoomtofit2(); m.ViewZoomout(); m.GraphicsRedraw2(); Log("  shot si9_sketch2 "+Bmp(Path.Combine(shotDir,"si9_sketch2.bmp"))); }
      sk.AddToDB=false;
      if(Extrude(len,false,"Boss-Extrude"+k)==null) return 3;
      z+=len; k++; }

    string cfg=((Configuration)m.GetActiveConfiguration()).Name;
    ((PartDoc)m).SetMaterialPropertyName2(cfg,@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\lang\english\sldmaterials\solidworks materials.sldmat","Plain Carbon Steel");
    bool rb=m.ForceRebuild3(false);
    var bodies=((object[])((PartDoc)m).GetBodies2((int)swBodyType_e.swSolidBody,true)).Cast<Body2>().ToArray();
    var box=(double[])((PartDoc)m).GetPartBox(true); var mp=(MassProperty)m.Extension.CreateMassProperty();
    Log($"rebuild={rb} bodies={bodies.Length} box=({(box[3]-box[0])/MM:F1} x {(box[4]-box[1])/MM:F1} x {(box[5]-box[2])/MM:F1}) vol={mp.Volume*1e9:F0} mm3 mass={mp.Mass:F3} kg");
    double vExp=Math.PI*R2*R2*Lc+Math.PI*R1*R1*(La+Lb); Log($"expected volume={vExp:F0} mm3");
    foreach(var b in bodies){ var q=(double[])b.GetBodyBox(); Log($"  body {b.Name}: z[{q[2]/MM:F0},{q[5]/MM:F0}] D={(q[3]-q[0])/MM:F1}"); }
    double[][] col={ new[]{0.70,0.72,0.76}, new[]{0.60,0.70,0.82}, new[]{0.80,0.74,0.62} };
    for(int i=0;i<bodies.Length && i<3;i++){ var mpv=(double[])bodies[i].MaterialPropertyValues2; if(mpv==null||mpv.Length<9) mpv=new double[]{0,0,0,1,1,0.5,0.4,0,0};
      mpv[0]=col[i][0]; mpv[1]=col[i][1]; mpv[2]=col[i][2]; bodies[i].MaterialPropertyValues2=mpv; }
    { var f=(Feature)m.FirstFeature(); var names=new List<string>(); while(f!=null){ names.Add(f.Name); f=(Feature)f.GetNextFeature(); } Log("tree: "+string.Join(", ",names.Skip(Math.Max(0,names.FindIndex(x=>x=="Origin"))))); }
    m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,true);
    Shot(Path.Combine(shotDir,"si9_1.bmp"),"*Isometric"); Shot(Path.Combine(shotDir,"si9_2.bmp"),"*Trimetric"); 
    // close-up of the step between the F2 and F1 parts (z = c) and of the body joint at z = c + b
    m.ShowNamedView2("*Isometric",-1); m.ViewZoomtofit2(); m.ClearSelection2(true); var stepF=EndFace(Lc); if(stepF!=null) ((Entity)stepF).Select4(false,null);
    m.ViewZoomToSelection(); m.ClearSelection2(true); for(int i=0;i<4;i++) m.ViewZoomout(); m.GraphicsRedraw2(); Log("  shot si9_step "+Bmp(Path.Combine(shotDir,"si9_step.bmp")));
    m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,false);
    m.ShowNamedView2("*Isometric",-1); m.ViewZoomtofit2();
    Log("SaveAs SLDPRT "+m.Extension.SaveAs3(sldprt,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent,null,null,ref er,ref wr)+$" e={er} w={wr}");
    Log("SaveAs STEP "+m.Extension.SaveAs3(step,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent|(int)swSaveAsOptions_e.swSaveAsOptions_Copy,null,null,ref er,ref wr)+$" e={er} w={wr}");
    sw.CloseDoc(m.GetTitle());
    var r=(ModelDoc2)sw.OpenDoc6(sldprt,(int)swDocumentTypes_e.swDocPART,(int)swOpenDocOptions_e.swOpenDocOptions_Silent,"",ref er,ref wr);
    bool rb2=r.ForceRebuild3(false); var rbodies=(object[])((PartDoc)r).GetBodies2((int)swBodyType_e.swSolidBody,true);
    var rmp=(MassProperty)r.Extension.CreateMassProperty(); Log($"Reopen e={er} rebuild={rb2} bodies={rbodies?.Length} mass={rmp.Mass:F3} kg STEP={File.Exists(step)}");
    sw.CloseDoc(r.GetTitle());
    return ok?0:3;
  }
}
