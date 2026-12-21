// Sİ 4 — instructor example (114 mm fitting): Sketch1 (Front, half longitudinal section) -> Revolve1 -> Sketch2 (Polygon S55 on face) ->
// Cut-Extrude1 20 mm (flip side) -> Cosmetic threads M36, M56 -> A4 drawing (Left view + Section A-A, model dimensions)
using System; using System.IO; using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;

class B {
  [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
  struct RECT{ public int L,T,R,B; }
  static SldWorks sw; static ModelDoc2 m; static SketchManager sk;
  const double MM=0.001;
  static void Log(string s){ Console.WriteLine(DateTime.Now.ToString("HH:mm:ss ")+s); Console.Out.Flush(); }
  static bool Bmp(ModelDoc2 d,string f){ var v=(ModelView)d.ActiveView; RECT r; GetClientRect(new IntPtr(v.GetViewHWndx64()),out r); return d.SaveBMP(f,r.R-r.L,r.B-r.T); }
  static void Sel(object e){ bool ok = e is SketchPoint p ? p.Select4(true,null) : ((SketchSegment)e).Select4(true,null); if(!ok) Log("  !select failed"); }
  static void SelOrigin(){ if(!m.Extension.SelectByID2("Point1@Origin","EXTSKETCHPOINT",0,0,0,true,0,null,0)) Log("  !origin select failed"); }
  static string St()=> ((swConstrainedStatus_e)((Sketch)sk.ActiveSketch).GetConstrainedStatus()).ToString();
  static void Rel(string c, params object[] e){ m.ClearSelection2(true); foreach(var x in e) Sel(x); m.SketchAddConstraints(c); m.ClearSelection2(true); if(St()=="swOverConstrained") Log("  OVER after "+c); }
  static void Set(DisplayDimension d,double v,string tag){ if(d==null){ Log("  !dimension null "+tag); return; } ((Dimension)d.GetDimension2(0)).SetSystemValue3(v*MM,(int)swSetValueInConfiguration_e.swSetValue_InThisConfiguration,null); m.ClearSelection2(true); if(St()=="swOverConstrained") Log("  OVER after dim "+tag); }
  static void DimH(object a,object b,double v,double tx,double ty){ m.ClearSelection2(true); Sel(a); Sel(b); Set((DisplayDimension)m.AddHorizontalDimension2(tx*MM,ty*MM,0),v,"H"+v); }
  static void DimV(object a,object b,double v,double tx,double ty){ m.ClearSelection2(true); Sel(a); Sel(b); Set((DisplayDimension)m.AddVerticalDimension2(tx*MM,ty*MM,0),v,"V"+v); }
  static void DimD(SketchSegment axis, SketchSegment line, double dia, double tx, double ty){
    m.ClearSelection2(true); Sel(axis); Sel(line); int err=0;
    var d=(DisplayDimension)m.Extension.AddSpecificDimension(tx*MM,ty*MM,0,(int)swDimensionType_e.swDiametricLinearDimension,ref err);
    if(d==null){ Log($"  !diam dim null Ø{dia} err={err}"); return; }
    ((Dimension)d.GetDimension2(0)).SetSystemValue3(dia*MM,(int)swSetValueInConfiguration_e.swSetValue_InThisConfiguration,null);
    m.ClearSelection2(true); if(!d.Diametric) Log("  !not diametric Ø"+dia); if(St()=="swOverConstrained") Log("  OVER after Ø"+dia); }
  static Feature PlaneByIndex(int idx){ int n=0; var f=(Feature)m.FirstFeature(); while(f!=null){ if(f.GetTypeName2()=="RefPlane"){ n++; if(n==idx) return f; } f=(Feature)f.GetNextFeature(); } return null; }
  static Edge CircEdge(double x,double r){ var bs=(object[])((PartDoc)m).GetBodies2((int)swBodyType_e.swSolidBody,true);
    foreach(var o in (object[])((Body2)bs[0]).GetEdges()){ var e=(Edge)o; var c=(Curve)e.GetCurve(); if(c==null||!c.IsCircle()) continue; var cp=(double[])c.CircleParams;
      if(Math.Abs(cp[0]*1000-x)<1e-3&&Math.Abs(cp[1])<1e-6&&Math.Abs(cp[2])<1e-6&&Math.Abs(cp[6]*1000-r)<1e-3) return e; } return null; }
  static void View3D(string file,string view){ m.ShowNamedView2(view,-1); m.ViewZoomtofit2(); m.GraphicsRedraw2(); Log("  shot "+Path.GetFileName(file)+" "+Bmp(m,file)); }

  [STAThread] static int Main(string[] a){
    string outDir=a[0], drwDir=a[1], shotDir=a[2]; Directory.CreateDirectory(outDir); Directory.CreateDirectory(drwDir); Directory.CreateDirectory(shotDir);
    string name="Part_SI4_v001"; string sldprt=Path.Combine(outDir,name+".SLDPRT"), step=Path.Combine(outDir,name+".STEP"), slddrw=Path.Combine(drwDir,name+".SLDDRW");
    int bgApp=-1,bgCol=-1; bool inputDim=false; double anim=-1; bool ok=true;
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
      m=(ModelDoc2)sw.NewDocument(tpl,0,0,0); Log("NewDocument part");
      m.Extension.SetUserPreferenceInteger((int)swUserPreferenceIntegerValue_e.swUnitSystem,0,(int)swUnitSystem_e.swUnitSystem_MMGS);
      m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewSketchRelations,0,false);
      sk=m.SketchManager;

      // ---------- Sketch1: half longitudinal section on Front ----------
      PlaneByIndex(1).Select2(false,0); sk.InsertSketch(true); Log("Sketch1 on Front");
      sk.AddToDB=true;
      var CL=(SketchSegment)sk.CreateCenterLine(0,0,0,114*MM,0,0);
      double[,] P={{0,14},{0,17},{1,18},{32,18},{32,17},{35,17},{35,27},{60,27},{60,32.5},{85,32.5},{85,26},{89,26},{89,28},{113,28},{114,27},{114,20},{39,20},{39,6},{37,6},{32,14}};
      int n=P.GetLength(0); var S=new SketchSegment[n];
      for(int i=0;i<n;i++){ int j=(i+1)%n; S[i]=(SketchSegment)sk.CreateLine(P[i,0]*MM,P[i,1]*MM,0,P[j,0]*MM,P[j,1]*MM,0); }
      SketchPoint Pt(int i){ var l=(SketchLine)S[i]; return (SketchPoint)l.GetStartPoint2(); }   // start point of segment i == P[i]
      // CL horizontal, starts at the origin
      Rel("sgHORIZONTAL2D",CL); m.ClearSelection2(true); Sel((SketchPoint)((SketchLine)CL).GetStartPoint2()); SelOrigin(); m.SketchAddConstraints("sgCOINCIDENT"); m.ClearSelection2(true);
      // close the contour: merge end of S[i] with start of S[i+1]
      for(int i=0;i<n;i++){ int j=(i+1)%n; Rel("sgMERGEPOINTS",(SketchPoint)((SketchLine)S[i]).GetEndPoint2(),Pt(j)); }
      for(int i=0;i<n;i++){ int j=(i+1)%n; double dx=P[j,0]-P[i,0], dy=P[j,1]-P[i,1];
        if(Math.Abs(dy)<1e-9) Rel("sgHORIZONTAL2D",S[i]); else if(Math.Abs(dx)<1e-9) Rel("sgVERTICAL2D",S[i]); }
      Log("Profile drawn: "+n+" lines, closed + H/V, status="+St());
      // anchor
      m.ClearSelection2(true); Sel(Pt(0)); SelOrigin(); m.SketchAddConstraints("sgVERTICALPOINTS2D"); m.ClearSelection2(true);
      Rel("sgVERTICALPOINTS2D", (SketchPoint)((SketchLine)CL).GetEndPoint2(), Pt(15));
      Rel("sgVERTICALPOINTS2D", Pt(19), Pt(3));       // cone starts where the M36 thread ends
      Log("Anchors, status="+St());
      // diameters (Ø across the centerline)
      DimD(CL,S[19],28,16,-30); DimD(CL,S[2],36,10,-40); DimD(CL,S[4],34,33,-48); DimD(CL,S[6],54,48,-56);
      DimD(CL,S[8],65,72,-64); DimD(CL,S[10],52,87,-56); DimD(CL,S[12],56,100,-48); DimD(CL,S[15],40,75,-40); DimD(CL,S[17],12,38,-32);
      // lengths (as on the instructor's sketch)
      DimH(Pt(0),(SketchPoint)((SketchLine)CL).GetEndPoint2(),114,57,-75);
      DimH(Pt(0),Pt(6),35,17,45);
      DimH(Pt(4),Pt(5),3,33,42);
      DimH(Pt(6),Pt(8),25,47,45);
      DimH(Pt(8),Pt(10),25,72,45);
      DimH(Pt(12),Pt(15),25,101,40);
      DimH(Pt(16),Pt(15),75,76,52);
      DimH(Pt(18),Pt(17),2,38,-12);
      DimH(Pt(1),Pt(2),1,-3,25); DimV(Pt(1),Pt(2),1,-6,17);
      DimH(Pt(13),Pt(14),1,117,33); DimV(Pt(13),Pt(14),1,120,27);
      string st1=St(); Log("Sketch1 status = "+st1); if(st1!="swFullyConstrained") ok=false;
      View3D(Path.Combine(shotDir,"si4_sketch.bmp"),"*Front");
      sk.InsertSketch(true);

      // ---------- Revolve1 ----------
      ((Feature)m.FeatureByPositionReverse(0)).Select2(false,0);
      var rev=m.FeatureManager.FeatureRevolve2(true,true,false,false,false,false,(int)swEndConditions_e.swEndCondBlind,0,2*Math.PI,0,false,false,0,0,0,0,0,true,true,true);
      Log("Revolve1 "+(rev!=null?rev.Name:"FAILED"));
      ((ModelView)m.ActiveView).DisplayMode=(int)swViewDisplayMode_e.swViewDisplayMode_ShadedWithEdges;
      m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,true);
      View3D(Path.Combine(shotDir,"si4_revolve.bmp"),"*Isometric");
      m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,false);

      // ---------- Sketch2: hexagon S55 on the shoulder face at x=60 ----------
      m.ClearSelection2(true);
      bool fsel=m.Extension.SelectByID2("","FACE",60*MM,30*MM,0,false,0,null,0);
      sk.InsertSketch(true); Log("Sketch2 on face x=60: "+fsel);
      var sk2=(Sketch)sk.ActiveSketch; var xf=(MathTransform)sk2.ModelToSketchTransform; var mu=(MathUtility)sw.GetMathUtility();
      double[] ToSk(double X,double Y,double Z){ var p=(MathPoint)mu.CreatePoint(new double[]{X*MM,Y*MM,Z*MM}); p=(MathPoint)p.MultiplyTransform(xf); return (double[])p.ArrayData; }
      var c0=ToSk(60,0,0); var f0=ToSk(60,0,27.5);   // flat midpoint on model +Z -> flats parallel to model Y
      Log($"  sketch centre=({c0[0]*1000:F3},{c0[1]*1000:F3}) flat=({f0[0]*1000:F3},{f0[1]*1000:F3})");
      var poly=(object[])sk.CreatePolygon(c0[0],c0[1],0,f0[0],f0[1],0,6,true);
      Log("  polygon segs="+(poly?.Length??0)+" status="+St());
      // centre on the axis: concentric with the Ø65 circular edge, S55 = inscribed circle Ø55, one flat parallel to model Y
      SketchArc ic=null; SketchLine flat=null;
      if(poly!=null) foreach(var o in poly){ var sg=(SketchSegment)o;
        if(sg.GetType()==(int)swSketchSegments_e.swSketchARC) ic=(SketchArc)sg;
        if(sg.GetType()==(int)swSketchSegments_e.swSketchLINE && !sg.ConstructionGeometry){ var l=(SketchLine)sg; var p=(SketchPoint)l.GetStartPoint2(); var q=(SketchPoint)l.GetEndPoint2();
          if(Math.Abs((p.X+q.X)/2-f0[0])<1e-4 && Math.Abs((p.Y+q.Y)/2-f0[1])<1e-4) flat=l; } }
      if(ic!=null){
        m.ClearSelection2(true); Sel((SketchPoint)ic.GetCenterPoint2()); SelOrigin(); m.SketchAddConstraints("sgCOINCIDENT"); m.ClearSelection2(true);
        Log("  centre on axis -> "+St());
        m.ClearSelection2(true); ((SketchSegment)ic).Select4(false,null); var dd=(DisplayDimension)m.AddDimension2(c0[0]+0.04,c0[1]+0.04,0);
        if(dd!=null) ((Dimension)dd.GetDimension2(0)).SetSystemValue3(0.055,(int)swSetValueInConfiguration_e.swSetValue_InThisConfiguration,null);
        m.ClearSelection2(true); Log("  S55 -> "+St());
      }
      if(flat==null && poly!=null) foreach(var o in poly){ var sg=(SketchSegment)o; if(sg.GetType()!=(int)swSketchSegments_e.swSketchLINE||sg.ConstructionGeometry) continue;
        var l=(SketchLine)sg; var p=(SketchPoint)l.GetStartPoint2(); var q=(SketchPoint)l.GetEndPoint2(); Log($"    line ({p.X*1000:F2},{p.Y*1000:F2})-({q.X*1000:F2},{q.Y*1000:F2})");
        if(flat==null && (Math.Abs(p.X-q.X)<1e-7 || Math.Abs(p.Y-q.Y)<1e-7)) flat=l; }
      Log("  inscribed circle="+(ic!=null)+" flat="+(flat!=null));
      if(flat!=null){ var p=(SketchPoint)flat.GetStartPoint2(); var q=(SketchPoint)flat.GetEndPoint2();
        Rel(Math.Abs(p.X-q.X)<Math.Abs(p.Y-q.Y)?"sgVERTICAL2D":"sgHORIZONTAL2D",(SketchSegment)flat); }
      string st2=St(); Log("Sketch2 status = "+st2); if(st2!="swFullyConstrained") ok=false;
      sk.InsertSketch(true);
      ((Feature)m.FeatureByPositionReverse(0)).Select2(false,0);
      var cut=m.FeatureManager.FeatureCut4(true,true,false,(int)swEndConditions_e.swEndCondBlind,0,0.020,0,false,false,false,false,0,0,false,false,false,false,false,true,true,true,true,false,0,0,false,false);
      Log("Cut-Extrude1 (20, flip side) "+(cut!=null?cut.Name:"FAILED"));

      // ---------- Cosmetic threads ----------
      m.ClearSelection2(true);
      var ed1=CircEdge(1,18); bool e1=ed1!=null&&((Entity)ed1).Select4(false,null);
      var t1=m.FeatureManager.InsertCosmeticThread2(0,31.67*MM,31*MM,"M36");
      Log($"CosmeticThread M36 sel={e1} ok={(t1!=null)}");
      m.ClearSelection2(true);
      var ed2=CircEdge(113,28); bool e2=ed2!=null&&((Entity)ed2).Select4(false,null);
      var t2=m.FeatureManager.InsertCosmeticThread2(0,50.05*MM,24*MM,"M56");
      Log($"CosmeticThread M56 sel={e2} ok={(t2!=null)}");
      m.ClearSelection2(true);

      string cfg=((Configuration)m.GetActiveConfiguration()).Name;
      ((PartDoc)m).SetMaterialPropertyName2(cfg,@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\lang\english\sldmaterials\solidworks materials.sldmat","Plain Carbon Steel");
      m.ForceRebuild3(false);
      var bodies=(object[])((PartDoc)m).GetBodies2((int)swBodyType_e.swSolidBody,true);
      var box=(double[])((PartDoc)m).GetPartBox(true);
      var mp=(MassProperty)m.Extension.CreateMassProperty(); var com=(double[])mp.CenterOfMass;
      Log($"bodies={bodies?.Length} box=({(box[3]-box[0])*1000:F3} x {(box[4]-box[1])*1000:F3} x {(box[5]-box[2])*1000:F3}) vol={mp.Volume*1e6:F4} cm3 mass={mp.Mass*1000:F3} g CoM=({com[0]*1000:F4},{com[1]*1000:F4},{com[2]*1000:F4})");
      var f=(Feature)m.FirstFeature(); while(f!=null){ string t=f.GetTypeName2(); if(t=="ProfileFeature"||t=="Revolution"||t=="ICE"||t=="Cut"||t=="CosmeticThread") Log("tree: "+f.Name+" ["+t+"]"); f=(Feature)f.GetNextFeature(); }

      m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swDisplayCosmeticThreads,0,true);
      m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swDisplayShadedCosmeticThreads,0,true);
      m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,true);
      ((ModelView)m.ActiveView).DisplayMode=(int)swViewDisplayMode_e.swViewDisplayMode_ShadedWithEdges;
      View3D(Path.Combine(shotDir,"si4_1.bmp"),"*Isometric");
      View3D(Path.Combine(shotDir,"si4_2.bmp"),"*Trimetric");
      m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,false);
      m.ShowNamedView2("*Isometric",-1); m.ViewZoomtofit2();
      int er=0,wr=0;
      Log("SaveAs SLDPRT "+m.Extension.SaveAs3(sldprt,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent,null,null,ref er,ref wr)+$" e={er} w={wr}");
      Log("SaveAs STEP "+m.Extension.SaveAs3(step,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent|(int)swSaveAsOptions_e.swSaveAsOptions_Copy,null,null,ref er,ref wr)+$" e={er} w={wr}");

      // ---------- Drawing: A4, first angle, Left view + Section A-A ----------
      try{
      string dtpl=sw.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplateDrawing);
      if(string.IsNullOrEmpty(dtpl)||!File.Exists(dtpl)) dtpl=sw.GetDocumentTemplate((int)swDocumentTypes_e.swDocDRAWING,"",0,0,0);
      var dm=(ModelDoc2)sw.NewDocument(dtpl,(int)swDwgPaperSizes_e.swDwgPaperA4sizeVertical,0.210,0.297); var dd2=(DrawingDoc)dm;
      string fmt=Path.Combine(@"C:\ProgramData\SolidWorks\SOLIDWORKS "+(int.Parse(sw.RevisionNumber().Split('.')[0])+1992),@"lang\english\sheetformat\a4 - gost_sh1_port.slddrt");
      var sheet=(Sheet)dd2.GetCurrentSheet();
      bool su=dd2.SetupSheet5(sheet.GetName(),(int)swDwgPaperSizes_e.swDwgPaperA4sizeVertical,(int)swDwgTemplates_e.swDwgTemplateCustom,1,2,true,fmt,0.210,0.297,"Default",true);
      Log("Drawing sheet GOST A4 first-angle 1:2: "+su+" fmt="+File.Exists(fmt));
      dm.Extension.SetUserPreferenceInteger((int)swUserPreferenceIntegerValue_e.swDetailingLinearDimPrecision,0,0);
      dm.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swDetailingSectionViewLabels_AboveView,0,true);
      var lv=dd2.CreateDrawViewFromModelView3(sldprt,"*Left",0.178,0.190,0);
      Log("Left view "+(lv!=null?lv.Name:"FAILED"));
      // vertical section line through the centre of the left view
      dd2.ActivateView(lv.Name);
      var outline=(double[])lv.GetOutline(); double cx=(outline[0]+outline[2])/2, cy=(outline[1]+outline[3])/2;
      var vxf=(MathTransform)lv.ModelToViewTransform;
      // half section like the instructor (Notch Offset): cutting line from the bottom to the axis, then out to the side
      var l1=(SketchSegment)dm.SketchManager.CreateLine(0,-0.040,0,0,0,0);
      var l2=(SketchSegment)dm.SketchManager.CreateLine(0,0,0,0.040,0,0);
      Log($"  section lines {(l1!=null)} {(l2!=null)} centre=({cx*1000:F1},{cy*1000:F1})");
      dm.ClearSelection2(true); l1.Select4(false,null); l2.Select4(true,null);
      var sv=dd2.CreateSectionViewAt5(0.088,cy,0,"A",(int)swCreateSectionViewAtOptions_e.swCreateSectionView_ChangeDirection,null,0);
      if(sv==null){ Log("  half section failed -> full section"); dd2.ActivateView(lv.Name); dm.ClearSelection2(true); l2.Select4(false,null); dm.EditDelete();
        var cl=(SketchSegment)dm.SketchManager.CreateLine(0,0.040,0,0,-0.040,0); dm.ClearSelection2(true); l1.Select4(false,null); dm.EditDelete(); cl.Select4(false,null);
        sv=dd2.CreateSectionViewAt5(0.088,cy,0,"A",(int)swCreateSectionViewAtOptions_e.swCreateSectionView_ChangeDirection,null,0); }
      Log("Section view "+(sv!=null?sv.Name:"FAILED"));
      if(sv!=null){ sv.RemoveAlignment();
        for(int it=0;it<3;it++){ var o2=(double[])sv.GetOutline(); var ps=(double[])sv.Position; double ocx=(o2[0]+o2[2])/2, ocy=(o2[1]+o2[3])/2;
          Log($"  it{it} pos=({ps[0]*1000:F1},{ps[1]*1000:F1}) outline centre=({ocx*1000:F1},{ocy*1000:F1})");
          sv.Position=new double[]{ps[0]+(0.094-ocx), ps[1]+(cy-ocy)}; dm.ForceRebuild3(false); } var so=(double[])sv.GetOutline(); Log($"  section outline x {so[0]*1000:F0}-{so[2]*1000:F0} y {so[1]*1000:F0}-{so[3]*1000:F0}"); }
      dm.ClearSelection2(true);
      // model dimensions (sketch dims marked for drawing) + cosmetic threads, then centre marks / auto-arrange
      int types=(int)(swInsertAnnotation_e.swInsertDimensionsMarkedForDrawing|swInsertAnnotation_e.swInsertCThreads);
      foreach(var v in new[]{sv}){ if(v==null) continue; dm.ClearSelection2(true); dm.Extension.SelectByID2(v.Name,"DRAWINGVIEW",0,0,0,false,0,null,0);
        var ann=(object[])dd2.InsertModelAnnotations3((int)swImportModelItemsSource_e.swImportModelItemsFromEntireModel,types,false,false,false,false);
        Log("  annotations in "+v.Name+": "+(ann?.Length??0));
        var dims=(object[])v.GetDisplayDimensions(); dm.ClearSelection2(true);
        if(dims!=null){ foreach(var o in dims){ var ddim=(DisplayDimension)o; ddim.SetPrecision3(0,-1,-1,-1); } dm.ClearSelection2(true);
          foreach(var o in dims) ((Annotation)((DisplayDimension)o).GetAnnotation()).Select3(true,null);
          Log("  auto-arrange "+v.Name+": "+dm.Extension.AlignDimensions((int)swAlignDimensionType_e.swAlignDimensionType_AutoArrange,0.001)); }
        dm.ClearSelection2(true); }
      try{ if(sv!=null){ var anns=(object[])sv.GetAnnotations(); int nn=0;
          if(anns!=null) foreach(var o in anns){ var an=(Annotation)o; if(an.GetType()!=(int)swAnnotationType_e.swNote) continue; var nt=(Note)an.GetSpecificAnnotation(); string tx=nt.GetText()??"";
            nn++; var so2=(double[])sv.GetOutline(); bool mv=an.SetPosition2(0.094,so2[3]+0.044,0); Log("  note '"+tx+"' moved="+mv); }
          Log("  view notes="+nn); } }catch(Exception ex){ Log("  label ERR "+ex.Message); }
      try{ if(sv!=null){ dm.ClearSelection2(true); dm.Extension.SelectByID2(sv.Name,"DRAWINGVIEW",0,0,0,false,0,null,0); Log("  centerline "+(dd2.InsertCenterLine2()!=null)); } }catch(Exception ex){ Log("  centerline ERR "+ex.Message); }
      try{ if(lv!=null){ dd2.ActivateView(lv.Name); Log("  centermarks "+lv.AutoInsertCenterMarks2(7,11,true,true,true,0.0025,0.0025,true,true,0)); } }catch(Exception ex){ Log("  centermarks ERR "+ex.Message); }
      dm.ClearSelection2(true);
      dm.ForceRebuild3(false);
      dm.ViewZoomtofit2(); dm.ViewZoomTo2(0.020,0.125,0,0.207,0.262,0); dm.GraphicsRedraw2();
      Log("  drawing shot "+Bmp(dm,Path.Combine(shotDir,"si4_drawing.bmp")));
      Log("  drawing PDF (for the image) "+dm.Extension.SaveAs3(Path.Combine(shotDir,"si4_drawing.pdf"),0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent|(int)swSaveAsOptions_e.swSaveAsOptions_Copy,null,null,ref er,ref wr));
      Log("SaveAs SLDDRW "+dm.Extension.SaveAs3(slddrw,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent,null,null,ref er,ref wr)+$" e={er} w={wr}");
      sw.CloseDoc(dm.GetTitle());
      }catch(Exception ex){ Log("DRAWING ERR "+ex); ok=false; }
      sw.CloseDoc(m.GetTitle());

      var r=(ModelDoc2)sw.OpenDoc6(sldprt,(int)swDocumentTypes_e.swDocPART,(int)swOpenDocOptions_e.swOpenDocOptions_Silent,"",ref er,ref wr);
      bool rb=r.ForceRebuild3(false); var rbodies=(object[])((PartDoc)r).GetBodies2((int)swBodyType_e.swSolidBody,true);
      Log($"Reopen e={er} rebuild={rb} bodies={rbodies?.Length} STEP={File.Exists(step)} {(File.Exists(step)?new FileInfo(step).Length:0)} bytes, SLDDRW={File.Exists(slddrw)}");
      sw.CloseDoc(r.GetTitle());
      return ok?0:3;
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
