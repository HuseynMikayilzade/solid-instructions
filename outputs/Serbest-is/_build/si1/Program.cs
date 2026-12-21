// Sİ 1, Variant 19 ("Прокладка") — instructor workflow:
// full circles + lines -> Trim Entities -> Sketch Fillet R5 -> centerline, relations, Smart Dimensions (fully defined) -> Boss-Extrude1 Mid Plane 20
using System; using System.IO; using System.Collections.Generic;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;

class B {
  [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
  struct RECT{ public int L,T,R,B; }
  static bool Bmp(string f){ var v=(ModelView)m.ActiveView; RECT r; GetClientRect(new IntPtr(v.GetViewHWndx64()),out r); return m.SaveBMP(f,r.R-r.L,r.B-r.T); }
  static SldWorks sw; static ModelDoc2 m; static SketchManager sk;
  const double MM = 0.001;
  static void Log(string s){ Console.WriteLine(DateTime.Now.ToString("HH:mm:ss ")+s); Console.Out.Flush(); }

  static Sketch Act()=> (Sketch)sk.ActiveSketch;
  static List<SketchSegment> Segs(){ var r=new List<SketchSegment>(); var o=(object[])Act().GetSketchSegments(); if(o!=null) foreach(var x in o) r.Add((SketchSegment)x); return r; }
  static SketchArc FindArc(double cx,double cy,double rr){
    foreach(var s in Segs()){ if(s.ConstructionGeometry || s.GetType()!=(int)swSketchSegments_e.swSketchARC) continue;
      var a=(SketchArc)s; var c=(SketchPoint)a.GetCenterPoint2();
      if(Math.Abs(c.X-cx*MM)<1e-5 && Math.Abs(c.Y-cy*MM)<1e-5 && Math.Abs(a.GetRadius()-rr*MM)<1e-5) return a; }
    Log($"  !arc not found c=({cx},{cy}) r={rr}"); return null; }
  static SketchLine FindLine(double mx,double my){
    SketchLine best=null; double bd=1e9;
    foreach(var s in Segs()){ if(s.ConstructionGeometry || s.GetType()!=(int)swSketchSegments_e.swSketchLINE) continue;
      var l=(SketchLine)s; var p=(SketchPoint)l.GetStartPoint2(); var q=(SketchPoint)l.GetEndPoint2();
      double d=Math.Pow((p.X+q.X)/2-mx*MM,2)+Math.Pow((p.Y+q.Y)/2-my*MM,2); if(d<bd){bd=d;best=l;} }
    return best; }
  static SketchPoint Near(object s,double x,double y){
    SketchPoint a,b;
    if(s is SketchLine l){ a=(SketchPoint)l.GetStartPoint2(); b=(SketchPoint)l.GetEndPoint2(); }
    else { var c=(SketchArc)s; a=(SketchPoint)c.GetStartPoint2(); b=(SketchPoint)c.GetEndPoint2(); }
    double da=Math.Pow(a.X-x*MM,2)+Math.Pow(a.Y-y*MM,2), db=Math.Pow(b.X-x*MM,2)+Math.Pow(b.Y-y*MM,2);
    return da<=db?a:b; }
  static SketchPoint Ctr(object s)=> (SketchPoint)((SketchArc)s).GetCenterPoint2();
  static void Sel(object e){ bool ok = e is SketchPoint p ? p.Select4(true,null) : ((SketchSegment)e).Select4(true,null); if(!ok) Log("  !select failed"); }
  static void SelOrigin(){ if(!m.Extension.SelectByID2("Point1@Origin","EXTSKETCHPOINT",0,0,0,true,0,null,0)) Log("  !origin select failed"); }
  static void Rel(string c, params object[] e){ m.ClearSelection2(true); foreach(var x in e) Sel(x); m.SketchAddConstraints(c); m.ClearSelection2(true); if(St()=="swOverConstrained") Log("  OVER after "+c); }
  static string Id(SketchPoint p){ var i=(int[])p.GetID(); return i[0]+":"+i[1]; }
  static void Join(object s1,object s2,double x,double y){
    var p=Near(s1,x,y); var q=Near(s2,x,y);
    if(Id(p)!=Id(q)) { Rel("sgMERGEPOINTS",p,q); Log($"  merged at ({x:F2},{y:F2})"); }
    Rel("sgTANGENT",s1,s2); }
  static void Set(DisplayDimension d,double v,string tag){ if(d==null){ Log("  !dimension null "+tag); return; } var dim=(Dimension)d.GetDimension2(0); dim.SetSystemValue3(v*MM,(int)swSetValueInConfiguration_e.swSetValue_InThisConfiguration,null); m.ClearSelection2(true); Log("  dim "+tag+" -> "+St()); }
  static void DimR(object s,double v,double tx,double ty){ m.ClearSelection2(true); Sel(s); Set((DisplayDimension)m.AddDimension2(tx*MM,ty*MM,0),v,"R"+v); }
  static void DimH(object a,object b,double v,double tx,double ty){ m.ClearSelection2(true); Sel(a); Sel(b); Set((DisplayDimension)m.AddHorizontalDimension2(tx*MM,ty*MM,0),v,"H"+v); }
  static void DimV(object a,object b,double v,double tx,double ty){ m.ClearSelection2(true); Sel(a); Sel(b); Set((DisplayDimension)m.AddVerticalDimension2(tx*MM,ty*MM,0),v,"V"+v); }
  static string St()=> ((swConstrainedStatus_e)Act().GetConstrainedStatus()).ToString();
  static void Trim(double x,double y,string what){ int n0=Segs().Count; m.ClearSelection2(true);
    bool sel=m.Extension.SelectByID2("","SKETCHSEGMENT",x*MM,y*MM,0,false,0,null,0); if(!sel) Log("  !trim select failed "+what);
    bool ok=sk.SketchTrim((int)swSketchTrimChoice_e.swSketchTrimClosest,x*MM,y*MM,0); Log($"  trim {what}: {ok} segs {n0}->{Segs().Count}"); m.ClearSelection2(true); }
  static void Shot(string file){ m.ShowNamedView2("*Front",-1); m.ViewZoomtofit2(); m.GraphicsRedraw2(); Log("  shot "+Path.GetFileName(file)+" "+Bmp(file)); }
  static Feature PlaneByIndex(int idx){ int n=0; var f=(Feature)m.FirstFeature(); while(f!=null){ if(f.GetTypeName2()=="RefPlane"){ n++; if(n==idx) return f; } f=(Feature)f.GetNextFeature(); } return null; }

  [STAThread] static int Main(string[] a){
    string outDir=a[0], shotDir=a[1]; Directory.CreateDirectory(outDir); Directory.CreateDirectory(shotDir);
    string name="Part_SI1_19_v001"; string sldprt=Path.Combine(outDir,name+".SLDPRT"), step=Path.Combine(outDir,name+".STEP");
    int bgApp=-1,bgCol=-1; bool inputDim=false; double anim=-1;
    try{
      sw=(SldWorks)Activator.CreateInstance(Type.GetTypeFromProgID("SldWorks.Application"));
      sw.Visible=true; sw.FrameState=(int)swWindowState_e.swWindowMaximized; sw.UserControl=false;
      Log("Start SW rev "+sw.RevisionNumber());
      inputDim=sw.GetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate);
      sw.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate,false);
      bgApp=sw.GetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance);
      bgCol=sw.GetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground);
      sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance,(int)swColorsBackgroundAppearance_e.swColorsBackgroundAppearance_Plain);
      sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground,0xFFFFFF);
      anim=sw.GetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed); sw.SetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed,0);

      string tpl=sw.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplatePart);
      if(string.IsNullOrEmpty(tpl)||!File.Exists(tpl)) tpl=sw.GetDocumentTemplate((int)swDocumentTypes_e.swDocPART,"",0,0,0);
      m=(ModelDoc2)sw.NewDocument(tpl,0,0,0); Log("NewDocument");
      m.Extension.SetUserPreferenceInteger((int)swUserPreferenceIntegerValue_e.swUnitSystem,0,(int)swUnitSystem_e.swUnitSystem_MMGS);
      sk=m.SketchManager; sk.AddToDB=true;
      m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewSketchRelations,0,false);

      PlaneByIndex(1).Select2(false,0); sk.InsertSketch(true); Log("Sketch1 on Front");
      const double tx=47.688577, ty=8.0, cx60=98.442888;
      // stage 1: full circles and lines (as in the instructor's walkthrough)
      foreach(var c in new[]{(-35.0,0.0),(35.0,0.0),(35.0,80.0),(-35.0,80.0)}){ sk.CreateCircleByRadius(c.Item1*MM,c.Item2*MM,0,15*MM); sk.CreateCircleByRadius(c.Item1*MM,c.Item2*MM,0,6*MM); }
      sk.CreateCircleByRadius(0,105*MM,0,20*MM); sk.CreateCircleByRadius(0,105*MM,0,10*MM);
      sk.CreateCircleByRadius(cx60*MM,40*MM,0,60*MM); sk.CreateCircleByRadius(-cx60*MM,40*MM,0,60*MM);
      sk.CreateLine(-35*MM,-15*MM,0,35*MM,-15*MM,0);
      sk.CreateLine(-35*MM,95*MM,0,35*MM,95*MM,0);
      // straight slot R10, 40 c-c
      sk.CreateLine(10*MM,20*MM,0,10*MM,60*MM,0); sk.CreateLine(-10*MM,60*MM,0,-10*MM,20*MM,0);
      sk.CreateArc(0,60*MM,0,10*MM,60*MM,0,-10*MM,60*MM,0,1); sk.CreateArc(0,20*MM,0,-10*MM,20*MM,0,10*MM,20*MM,0,1);
      Log("Stage 1 drawn, segs="+Segs().Count);
      Shot(Path.Combine(shotDir,"si1_stage1.bmp"));

      // stage 2: Trim Entities (power trim, closest)
      Trim(0,85,"lug circle bottom");
      Trim(0,95,"top line middle");
      Trim(22.01,7.5,"R15 BR inner"); Trim(-22.01,7.5,"R15 BL inner");
      Trim(22.01,72.5,"R15 TR inner"); Trim(-22.01,72.5,"R15 TL inner");
      Trim(158.44,40,"R60 right outer"); Trim(-158.44,40,"R60 left outer");

      // stage 3: Sketch Fillet R5 at the two lug corners
      {
        m.ClearSelection2(true);
        bool s1=m.Extension.SelectByID2("","SKETCHPOINT",17.320508*MM,95*MM,0,false,0,null,0);
        bool s2=m.Extension.SelectByID2("","SKETCHPOINT",-17.320508*MM,95*MM,0,true,0,null,0);
        var fl=sk.CreateFillet(5*MM,(int)swConstrainedCornerAction_e.swConstrainedCornerDeleteGeometry);
        Log($"  fillet R5 both corners: sel={s1}/{s2} ok={(fl!=null)} status={St()}"); m.ClearSelection2(true);
      }
      Log("After trim+fillet segs="+Segs().Count+" status="+St());

      // centerline from Origin to lug centre
      var CL=(SketchSegment)sk.CreateCenterLine(0,0,0,0,105*MM,0);
      Rel("sgVERTICAL2D",CL);
      m.ClearSelection2(true); Sel(Near(CL,0,0)); SelOrigin(); m.SketchAddConstraints("sgCOINCIDENT"); m.ClearSelection2(true);

      // re-identify trimmed entities
      var A1=FindArc(35,0,15); var A3=FindArc(35,80,15); var A7=FindArc(-35,80,15); var A9=FindArc(-35,0,15);
      var A2=FindArc(cx60,40,60); var A8=FindArc(-cx60,40,60); var A5=FindArc(0,105,20);
      var A4=FindArc(24.494897,100,5); var A6=FindArc(-24.494897,100,5);
      var H1=FindArc(-35,0,6); var H2=FindArc(35,0,6); var H3=FindArc(35,80,6); var H4=FindArc(-35,80,6); var H5=FindArc(0,105,10);
      var S3=FindArc(0,60,10); var S4=FindArc(0,20,10); var S1=FindLine(10,40); var S2=FindLine(-10,40);
      var L1=FindLine(0,-15); var L2=FindLine(30,95); var L3=FindLine(-30,95);
      Rel("sgMERGEPOINTS", Near(CL,0,105), Ctr(A5));

      // connectivity + tangency at every junction
      Join(L1,A1,35,-15); Join(A1,A2,tx,ty); Join(A2,A3,tx,80-ty); Join(A3,L2,35,95);
      Join(L3,A7,-35,95); Join(A7,A8,-tx,80-ty); Join(A8,A9,-tx,ty); Join(A9,L1,-35,-15);
      Join(L2,A4,24.494897,95); Join(A4,A5,19.595918,101); Join(A5,A6,-19.595918,101); Join(A6,L3,-24.494897,95);
      Join(S1,S3,10,60); Join(S3,S2,-10,60); Join(S2,S4,-10,20); Join(S4,S1,10,20);
      Log("Junctions done, status="+St());

      // positional / equality relations
      Rel("sgHORIZONTAL2D",L2); Rel("sgHORIZONTAL2D",L3);
      m.ClearSelection2(true); Sel(Ctr(A1)); SelOrigin(); m.SketchAddConstraints("sgHORIZONTALPOINTS2D"); m.ClearSelection2(true);
      Rel("sgSYMMETRIC", Ctr(A9), Ctr(A1), CL);
      Rel("sgVERTICALPOINTS2D", Ctr(A1), Ctr(A3));
      Rel("sgSYMMETRIC", Ctr(A7), Ctr(A3), CL);
      Rel("sgCONCENTRIC",H1,A9); Rel("sgCONCENTRIC",H2,A1); Rel("sgCONCENTRIC",H3,A3); Rel("sgCONCENTRIC",H4,A7); Rel("sgCONCENTRIC",H5,A5);
      Rel("sgCOINCIDENT", Ctr(S4), CL); Rel("sgCOINCIDENT", Ctr(S3), CL);
      Rel("sgSAMELENGTH",A1,A3,A7,A9); Rel("sgSAMELENGTH",A2,A8);
      Rel("sgSAMELENGTH",H1,H2,H3,H4); Rel("sgSAMELENGTH",S3,S4);
      Log("Relations done, status="+St());

      // Smart Dimensions as on the drawing
      DimH(Ctr(A9),Ctr(A1),70,0,-32);
      DimV(Ctr(A1),Ctr(A3),80,-72,40);
      DimV(Ctr(A3),Ctr(A5),25,-72,100);
      DimV(Ctr(A1),Ctr(S4),20,22,10);
      DimV(Ctr(S4),Ctr(S3),40,22,40);
      DimR(A1,15,62,-22);
      DimR(A2,60,75,40);
      DimR(A5,20,28,128);
      DimR(H5,20,-30,128);
      DimR(H2,12,58,14);
      DimR(S4,10,28,4);
      string status=St(); Log("Sketch1 status = "+status);
      Shot(Path.Combine(shotDir,"si1_sketch.bmp"));

      sk.InsertSketch(true);
      ((Feature)m.FeatureByPositionReverse(0)).Select2(false,0);
      var fe=m.FeatureManager.FeatureExtrusion3(true,false,false,(int)swEndConditions_e.swEndCondMidPlane,0,0.020,0,false,false,false,false,0,0,false,false,false,false,true,true,true,0,0,false);
      Log("Boss-Extrude1 (Mid Plane 20) "+(fe!=null?fe.Name:"FAILED"));

      string cfg=((Configuration)m.GetActiveConfiguration()).Name;
      string matdb=@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\lang\english\sldmaterials\solidworks materials.sldmat";
      ((PartDoc)m).SetMaterialPropertyName2(cfg,matdb,"Plain Carbon Steel");
      string db; string mat=((PartDoc)m).GetMaterialPropertyName2(cfg,out db); Log("Material = "+mat);
      m.ForceRebuild3(false);
      ((ModelView)m.ActiveView).DisplayMode=(int)swViewDisplayMode_e.swViewDisplayMode_ShadedWithEdges;

      var bodies=(object[])((PartDoc)m).GetBodies2((int)swBodyType_e.swSolidBody,true);
      var box=(double[])((PartDoc)m).GetPartBox(true);
      var mp=(MassProperty)m.Extension.CreateMassProperty();
      var com=(double[])mp.CenterOfMass;
      Log($"bodies={bodies?.Length} box=({(box[3]-box[0])*1000:F3} x {(box[4]-box[1])*1000:F3} x {(box[5]-box[2])*1000:F3}) vol={mp.Volume*1e6:F3} cm3 mass={mp.Mass*1000:F3} g CoM=({com[0]*1000:F6}, {com[1]*1000:F6}, {com[2]*1000:F6})");
      var f=(Feature)m.FirstFeature(); while(f!=null){ string t=f.GetTypeName2(); if(t=="ProfileFeature"||t=="Extrusion") Log("tree: "+f.Name+" ["+t+"]"); f=(Feature)f.GetNextFeature(); }

      m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,true);
      string[] views={"*Isometric","*Trimetric"};
      for(int k=0;k<2;k++){ m.ShowNamedView2(views[k],-1); m.ViewZoomtofit2(); m.GraphicsRedraw2(); Log(views[k]+" "+Bmp(Path.Combine(shotDir,"si1_"+(k+1)+".bmp"))); }
      m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,false);
      m.ShowNamedView2("*Isometric",-1); m.ViewZoomtofit2();

      int e=0,w=0;
      Log("SaveAs SLDPRT "+m.Extension.SaveAs3(sldprt,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent,null,null,ref e,ref w)+$" e={e} w={w}");
      Log("SaveAs STEP "+m.Extension.SaveAs3(step,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent|(int)swSaveAsOptions_e.swSaveAsOptions_Copy,null,null,ref e,ref w)+$" e={e} w={w}");
      sw.CloseDoc(m.GetTitle());
      var r=(ModelDoc2)sw.OpenDoc6(sldprt,(int)swDocumentTypes_e.swDocPART,(int)swOpenDocOptions_e.swOpenDocOptions_Silent,"",ref e,ref w);
      bool rb=r.ForceRebuild3(false); var rbodies=(object[])((PartDoc)r).GetBodies2((int)swBodyType_e.swSolidBody,true);
      Log($"Reopen e={e} rebuild={rb} bodies={rbodies?.Length} STEP={File.Exists(step)} {(File.Exists(step)?new FileInfo(step).Length:0)} bytes");
      sw.CloseDoc(r.GetTitle());
      return status=="swFullyConstrained"?0:3;
    } catch(Exception ex){ Log("ERR "+ex); return 1; }
    finally{
      if(sw!=null){ try{
        sw.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate,inputDim);
        if(bgApp>=0){ sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance,bgApp);
          sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground,bgCol); }
        if(anim>=0) sw.SetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed,anim);
        sw.CloseAllDocuments(true); sw.ExitApp(); }catch{} }
    }
  }
}
