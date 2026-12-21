// Sİ 8 variant 8 (figure b): weldment frame a=550, b=550, c=1000, d=1000, ISO rectangular tube 120 x 80 x 8.
// Instructor sequence: 3D sketch (rectangle, 4 equal legs, second rectangle at "a", bracing) -> Structural Member (groups) -> End Cap on the legs.
// usage: si8.exe <outDir> <shotDir>
using System; using System.IO; using System.Linq; using System.Collections.Generic;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;

class B {
  [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
  struct RECT{ public int L,T,R,B; }
  static SldWorks sw; static ModelDoc2 m; static SketchManager sk;
  const double MM=0.001;
  const double A=550, Bd=550, C=1000, D=1000;   // variant 8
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
    try{ Start(); return a[0]=="probe" ? Probe() : Build(a[0],a[1]); }
    catch(Exception ex){ Log("ERR "+ex); return 1; }
    finally{ Stop(); }
  }

  static int CountFeat(){ int n=0; var f=(Feature)m.FirstFeature(); while(f!=null){ n++; f=(Feature)f.GetNextFeature(); } return n; }
  static int Probe(){
    int year=int.Parse(sw.RevisionNumber().Split('.')[0])+1992;
    string prof=$@"C:\ProgramData\SolidWorks\SOLIDWORKS {year}\weldment profiles\iso\rectangular tube.sldlfp";
    var cfgs=(string[])sw.GetConfigurationNames(prof); Log("configs: "+string.Join(" | ",cfgs));
    string tpl=sw.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplatePart);
    if(string.IsNullOrEmpty(tpl)||!File.Exists(tpl)) tpl=sw.GetDocumentTemplate((int)swDocumentTypes_e.swDocPART,"",0,0,0);
    m=(ModelDoc2)sw.NewDocument(tpl,0,0,0); sk=m.SketchManager; var fm=m.FeatureManager;
    m.Extension.SelectByID2("Front Plane","PLANE",0,0,0,false,0,null,0); sk.InsertSketch(true);
    var ln=(SketchSegment)sk.CreateLine(0,0,0,0.5,0,0); sk.InsertSketch(true);
    Feature skF=(Feature)m.FeatureByPositionReverse(0); Log("sketch feature "+skF.Name+" "+skF.GetTypeName2());
    { sw.UserControl=true; int e1=0,w1=0; var lib=(ModelDoc2)sw.OpenDoc6(prof,(int)swDocumentTypes_e.swDocPART,(int)swOpenDocOptions_e.swOpenDocOptions_Silent|(int)swOpenDocOptions_e.swOpenDocOptions_ReadOnly,cfgs[cfgs.Length-1],ref e1,ref w1);
      Log($"library open {(lib!=null)} e={e1} w={w1} type={(lib==null?-1:lib.GetType())}"); int ae=0; sw.ActivateDoc3(m.GetTitle(),false,0,ref ae);
      m.ClearSelection2(true); m.Extension.SelectByID2("Line1@"+skF.Name,"EXTSKETCHSEGMENT",0,0,0,false,0,null,0);
      var f0=fm.InsertStructuralWeldment(prof,1,0); Log("  W1 -> "+(f0!=null)); if(f0!=null) return 0;
      m.ClearSelection2(true); m.Extension.SelectByID2("Line1@"+skF.Name,"EXTSKETCHSEGMENT",0,0,0,false,0,null,0);
      var f2=fm.InsertStructuralWeldment2(prof,1,0,false); Log("  W2 -> "+(f2!=null)); if(f2!=null) return 0;
      m.ClearSelection2(true); m.Extension.SelectByID2("Line1@"+skF.Name,"EXTSKETCHSEGMENT",0,0,0,false,0,null,0);
      var f5=fm.InsertStructuralWeldment5(prof,1,false,null,cfgs[cfgs.Length-1]); Log("  W5 after open -> "+(f5!=null)); if(f5!=null) return 0; }
    foreach(int mark in new[]{0,1}){
      foreach(var cfg in new[]{cfgs[cfgs.Length-1], cfgs[0]}){
        m.ClearSelection2(true); bool sel=m.Extension.SelectByID2("Line1@"+skF.Name,"EXTSKETCHSEGMENT",0,0,0,false,mark,null,0);
        var f=fm.InsertStructuralWeldment5(prof,1,false,null,cfg); Log($"  W5(null groups) mark={mark} cfg='{cfg}' sel={sel} -> {(f!=null)}"); if(f!=null){ Log("    OK name="+f.Name); return 0; }
        m.ClearSelection2(true); sel=m.Extension.SelectByID2("Line1@"+skF.Name,"EXTSKETCHSEGMENT",0,0,0,false,mark,null,0);
        var g=fm.CreateStructuralMemberGroup(); g.Segments=new object[]{ ((object[])((Sketch)skF.GetSpecificFeature2()).GetSketchSegments())[0] };
        f=fm.InsertStructuralWeldment5(prof,1,false,new object[]{g},cfg); Log($"  W5(group) mark={mark} cfg='{cfg}' sel={sel} -> {(f!=null)}"); if(f!=null){ Log("    OK name="+f.Name); return 0; }
      }
    }
    return 3;
  }

  static int Build(string outDir,string shotDir){
    outDir=Path.GetFullPath(outDir); shotDir=Path.GetFullPath(shotDir); Directory.CreateDirectory(outDir); Directory.CreateDirectory(shotDir);
    bool ok=true; int er=0,wr=0;
    string name="Part_SI8_v002", sldprt=Path.Combine(outDir,name+".SLDPRT"), step=Path.Combine(outDir,name+".STEP");
    int year=int.Parse(sw.RevisionNumber().Split('.')[0])+1992;
    string prof=$@"C:\ProgramData\SolidWorks\SOLIDWORKS {year}\weldment profiles\iso\rectangular tube.sldlfp";
    var cfgs=(string[])sw.GetConfigurationNames(prof); string size=cfgs?.FirstOrDefault(c=>c.Replace(" ","")=="120x80x8");
    Log($"profile {File.Exists(prof)} configs={cfgs?.Length} -> '{size}'"); if(size==null){ Log("  sizes: "+string.Join("; ",cfgs??new string[0])); return 5; }

    string tpl=sw.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplatePart);
    if(string.IsNullOrEmpty(tpl)||!File.Exists(tpl)) tpl=sw.GetDocumentTemplate((int)swDocumentTypes_e.swDocPART,"",0,0,0);
    m=(ModelDoc2)sw.NewDocument(tpl,0,0,0); sk=m.SketchManager;
    m.Extension.SetUserPreferenceInteger((int)swUserPreferenceIntegerValue_e.swUnitSystem,0,(int)swUnitSystem_e.swUnitSystem_MMGS);
    m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewSketchRelations,0,false);

    // ---------- 3D sketch ----------
    // X along c, Z along b, Y up; top rectangle corner A at the origin, legs go down by d
    sk.Insert3DSketch(true); sk.AddToDB=true;
    double[] pA={0,0,0}, pB={C,0,0}, pC={C,0,Bd}, pD={0,0,Bd};
    double[] dn(double[] p,double h)=>new[]{p[0],p[1]-h,p[2]};
    // 3) rectangle (top), sides Along X / Along Z, anchored at the origin
    var tAB=L(pA,pB); var tBC=L(pB,pC); var tCD=L(pC,pD); var tDA=L(pD,pA);
    Rel("sgMERGEPOINTS",P1(tAB),P0(tBC)); Rel("sgMERGEPOINTS",P1(tBC),P0(tCD)); Rel("sgMERGEPOINTS",P1(tCD),P0(tDA)); Rel("sgMERGEPOINTS",P1(tDA),P0(tAB));
    Rel("sgCOINCIDENT",P0(tAB),"ORIGIN");
    Rel("sgALONGX3D",tAB); Rel("sgALONGX3D",tCD); Rel("sgALONGZ3D",tBC); Rel("sgALONGZ3D",tDA);
    m.ClearSelection2(true); Sel(tAB); Dim(m.AddDimension2(C/2*MM,60*MM,-60*MM),C*MM,"c");
    m.ClearSelection2(true); Sel(tDA); Dim(m.AddDimension2(-60*MM,60*MM,Bd/2*MM),Bd*MM,"b");
    Log("top rectangle status="+St());
    foreach(var (g,n) in new[]{(tAB,"tAB"),(tDA,"tDA")}){ var cs=(string[])g.GetConstraints(); Log($"   {n} constraints: {(cs==null?"none":string.Join(",",cs))}"); }
    { var rs=(object[])P0(tAB).GetRelations(); Log("   A point relations: "+(rs==null?"none":string.Join(",",rs.Cast<SketchRelation>().Select(x=>((swConstraintType_e)x.GetRelationType()).ToString())))); }
    // 6-7) four vertical legs from the corners, Equal, one dimension d
    var legs=new[]{ L(pA,dn(pA,D)), L(pB,dn(pB,D)), L(pC,dn(pC,D)), L(pD,dn(pD,D)) };
    var corners=new[]{ P0(tAB), P0(tBC), P0(tCD), P0(tDA) };
    for(int i=0;i<4;i++){ Rel("sgMERGEPOINTS",P0(legs[i]),corners[i]); Rel("sgALONGY3D",legs[i]); }
    m.ClearSelection2(true); foreach(var l in legs) Sel(l); m.SketchAddConstraints("sgSAMELENGTH"); m.ClearSelection2(true);
    m.ClearSelection2(true); Sel(legs[3]); Dim(m.AddDimension2(-80*MM,-D/2*MM,(Bd+40)*MM),D*MM,"d");
    Log("legs status="+St());
    // 8-9) second rectangle at distance a below the top, corners on the legs
    var mAB=L(dn(pA,A),dn(pB,A)); var mBC=L(dn(pB,A),dn(pC,A)); var mCD=L(dn(pC,A),dn(pD,A)); var mDA=L(dn(pD,A),dn(pA,A));
    Rel("sgMERGEPOINTS",P1(mAB),P0(mBC)); Rel("sgMERGEPOINTS",P1(mBC),P0(mCD)); Rel("sgMERGEPOINTS",P1(mCD),P0(mDA)); Rel("sgMERGEPOINTS",P1(mDA),P0(mAB));
    var mc=new[]{ P0(mAB), P0(mBC), P0(mCD), P0(mDA) };
    for(int i=0;i<4;i++) Rel("sgCOINCIDENT",mc[i],legs[i]);
    Rel("sgPARALLEL",mAB,tAB); Rel("sgPARALLEL",mBC,tBC); Rel("sgPARALLEL",mCD,tCD);
    m.ClearSelection2(true); Sel(corners[3]); Sel(mc[3]); Dim(m.AddDimension2(-60*MM,-A/2*MM,(Bd+60)*MM),A*MM,"a");
    Log("second rectangle status="+St());
    // 10-11) bracing: on the b-face (x=0) and on the c-face (z=0), from the lower corners to the middle of the top edge
    var M1=new[]{0,0,Bd/2}; var M2=new[]{C/2,0,0};
    var br1=L(dn(pA,A),M1); var br2=L(M1,dn(pD,A)); var br3=L(dn(pA,A),M2); var br4=L(M2,dn(pB,A));
    Rel("sgMERGEPOINTS",P0(br1),mc[0]); Rel("sgMERGEPOINTS",P1(br2),mc[3]); Rel("sgMERGEPOINTS",P1(br1),P0(br2)); Rel("sgATMIDDLE",P1(br1),tDA);
    Rel("sgMERGEPOINTS",P0(br3),mc[0]); Rel("sgMERGEPOINTS",P1(br4),mc[1]); Rel("sgMERGEPOINTS",P1(br3),P0(br4)); Rel("sgATMIDDLE",P1(br3),tAB);
    string st=St(); Log("3D sketch final status="+st); if(st!="swFullyConstrained") ok=false;
    m.ShowNamedView2("*Isometric",-1); m.ViewZoomtofit2(); m.GraphicsRedraw2(); Log("  shot si8_sketch "+Bmp(Path.Combine(shotDir,"si8_sketch.bmp")));
    sk.AddToDB=false; sk.Insert3DSketch(true);

    // ---------- 12-15) Structural Member, ISO rectangular tube 120 x 80 x 8, one group per plane/direction ----------
    var fm=m.FeatureManager;
    var wf=fm.InsertWeldmentFeature(); Log("Weldment feature "+(wf!=null?wf.Name:"FAILED"));
    // re-read the segments from the closed 3D sketch and sort them into the groups by geometry
    Feature skF=null; { var f=(Feature)m.FirstFeature(); while(f!=null){ if(f.GetTypeName2()=="3DProfileFeature") skF=f; f=(Feature)f.GetNextFeature(); } }
    var sks=((object[])((Sketch)skF.GetSpecificFeature2()).GetSketchSegments()).Cast<SketchSegment>().Where(x=>!x.ConstructionGeometry).ToList();
    Log($"sketch {skF.Name}: {sks.Count} segments");
    (double x,double y,double z) Q(SketchPoint p)=>(p.X/MM,p.Y/MM,p.Z/MM);
    bool Top(SketchSegment g)=>Math.Abs(Q(P0(g)).y)<1e-3&&Math.Abs(Q(P1(g)).y)<1e-3;
    bool Mid(SketchSegment g)=>Math.Abs(Q(P0(g)).y+A)<1e-3&&Math.Abs(Q(P1(g)).y+A)<1e-3;
    bool Leg(SketchSegment g)=>Math.Abs(Q(P0(g)).x-Q(P1(g)).x)<1e-3&&Math.Abs(Q(P0(g)).z-Q(P1(g)).z)<1e-3;
    bool BrX(SketchSegment g)=>!Top(g)&&!Mid(g)&&!Leg(g)&&Math.Abs(Q(P0(g)).x)<1e-3&&Math.Abs(Q(P1(g)).x)<1e-3;
    bool BrZ(SketchSegment g)=>!Top(g)&&!Mid(g)&&!Leg(g)&&Math.Abs(Q(P0(g)).z)<1e-3&&Math.Abs(Q(P1(g)).z)<1e-3;
    SketchSegment[][] groups={ sks.Where(Top).ToArray(), sks.Where(Mid).ToArray(), sks.Where(Leg).ToArray(), sks.Where(BrX).ToArray(), sks.Where(BrZ).ToArray() };
    Log("group sizes: "+string.Join(",",groups.Select(g=>g.Length)));
    // the profile library part must be loaded (open read-only in the chosen size), otherwise InsertStructuralWeldment returns null.
    // InsertStructuralWeldment3/4/5 (groups) return null on this SOLIDWORKS 2027 install, so each group is its own Structural Member (same geometry).
    { sw.UserControl=true; int e1=0,w1=0; var lib=(ModelDoc2)sw.OpenDoc6(prof,(int)swDocumentTypes_e.swDocPART,(int)swOpenDocOptions_e.swOpenDocOptions_Silent|(int)swOpenDocOptions_e.swOpenDocOptions_ReadOnly,size,ref e1,ref w1);
      Log($"profile library open {(lib!=null)} e={e1} active cfg={(lib==null?"":((Configuration)lib.GetActiveConfiguration()).Name)}"); int ae=0; sw.ActivateDoc3(m.GetTitle(),false,0,ref ae); }
    // Instructor: ONE Structural Member with several groups (Group1 = top 4 tubes, new group per plane/direction).
    // Members of a later group are trimmed against the earlier groups inside the same feature, so the bracing ends sit flush.
    // InsertStructuralWeldment5(groups) returns null here, so: create it from Group1 (selection), then add the other groups by editing its definition.
    var memb=new List<Feature>(); Feature smf=null; string[] gn={"top frame","middle frame","legs","bracing b-face","bracing c-face"};
    for(int k=0;k<groups.Length;k++){
      m.ClearSelection2(true); int ns=0; foreach(var g in groups[k]) if(m.Extension.SelectByID2(g.GetName()+"@"+skF.Name,"EXTSKETCHSEGMENT",0,0,0,true,0,null,0)) ns++;
      var f=fm.InsertStructuralWeldment(prof,(int)swConnectedSegmentsOption_e.swConnectedSegments_SimpleCut,0);
      if(f!=null) f.Name="Structural Member"+(k+1);
      if(f!=null && k==4){ // c-face bracing: turn the profile 90° so its 80 mm side lies across the face, like the frame tube it meets
        var d=(StructuralMemberFeatureData)f.GetDefinition(); d.AccessSelections(m,null); d.RotationAngle=Math.PI/2; Log($"  rotate profile 90° -> {f.ModifyDefinition(d,m,null)}"); }
      Log($"Structural Member for {gn[k]} ({ns} segments): {(f!=null?f.Name:"FAILED")}"); if(f==null) return 3; smf=f; memb.Add(f); }
    List<Body2> BodiesOf(Feature f){ var l=new List<Body2>(); foreach(Face2 x in (object[])f.GetFaces()){ var b=(Body2)x.GetBody(); if(!l.Any(y=>y.Name==b.Name)) l.Add(b);} return l; }
    bool Has(Body2 b,double x,double y,double z){ var bb=(double[])b.GetBodyBox(); double e=1e-4; return x*MM>=bb[0]-e&&x*MM<=bb[3]+e&&y*MM>=bb[1]-e&&y*MM<=bb[4]+e&&z*MM>=bb[2]-e&&z*MM<=bb[5]+e; }
    // trim each pair of braces to the top tube it meets (End trim, bodies as boundary)
    // upper ends -> the top tube they meet; lower ends -> the two legs they meet (End trim, bodies as boundary, selection marks 1/2)
    var pairs=new[]{ (memb[3], memb[0], new[]{ new double[]{0,0,Bd/2} }), (memb[4], memb[0], new[]{ new double[]{C/2,0,0} }),
                     (memb[3], memb[2], new[]{ new double[]{0,-A,0}, new double[]{0,-A,Bd} }), (memb[4], memb[2], new[]{ new double[]{0,-A,0}, new double[]{C,-A,0} }) };
    int nTrim=0;
    foreach(var (bf,toolF,pts) in pairs){
      var tb=BodiesOf(bf).ToArray(); var tool=BodiesOf(toolF).Where(b=>pts.Any(pt=>Has(b,pt[0],pt[1],pt[2]))).ToArray();
      int before=CountFeat();
      // InsertWeldmentTrimFeature2(bodies as arguments) returns a feature that does not stay in the tree; the selection form works
      m.ClearSelection2(true); var sm=(SelectionMgr)m.SelectionManager;
      foreach(var b in tb){ var sd=sm.CreateSelectData(); sd.Mark=1; b.Select2(true,sd); }
      foreach(var b in tool){ var sd=sm.CreateSelectData(); sd.Mark=2; b.Select2(true,sd); }
      var tf=fm.InsertWeldmentTrimFeature((int)swSolidworksWeldmentEndCondOptions_e.swEndConditionTrim);
      bool kept=tf!=null && CountFeat()>before; if(kept) tf.Name="Trim/Extend"+(++nTrim);
      Log($"Trim/Extend (End trim) {bf.Name}: {tb.Length} bodies by {tool.Length} -> {(kept?tf.Name:"FAILED")}"); if(!kept) ok=false;
    }
    var bodies=(object[])((PartDoc)m).GetBodies2((int)swBodyType_e.swSolidBody,true); Log("bodies after members="+bodies?.Length);
    string Bx(Body2 b){ var q=(double[])b.GetBodyBox(); return $"x[{q[0]/MM:F0},{q[3]/MM:F0}] y[{q[1]/MM:F0},{q[4]/MM:F0}] z[{q[2]/MM:F0},{q[5]/MM:F0}]"; }
    foreach(var b in BodiesOf(memb[0])) Log("  top  "+Bx(b));
    foreach(var b in BodiesOf(memb[3]).Concat(BodiesOf(memb[4]))) Log("  brace "+Bx(b));
    ((ModelView)m.ActiveView).DisplayMode=(int)swViewDisplayMode_e.swViewDisplayMode_ShadedWithEdges;
    Shot(Path.Combine(shotDir,"si8_members.bmp"),"*Isometric");

    // ---------- 16) End Cap on the four leg ends (planar end faces at y = -d) ----------
    m.ClearSelection2(true); int nf=0;
    foreach(Body2 b in (object[])((PartDoc)m).GetBodies2((int)swBodyType_e.swSolidBody,true))
      foreach(Face2 f in (object[])b.GetFaces()){
        var su=(Surface)f.GetSurface(); if(!su.IsPlane()) continue; var pp=(double[])su.PlaneParams; // nx,ny,nz,px,py,pz
        var bx=(double[])f.GetBox(); if(Math.Abs(pp[1])>0.99 && Math.Abs(bx[1]+D*MM)<1e-5 && Math.Abs(bx[4]+D*MM)<1e-5){ ((Entity)f).Select4(true,null); nf++; } }
    Log("leg end faces selected="+nf);
    var ec=fm.InsertEndCapFeature3(0.005,false,false,0,0,0,false,0,false,(int)swEndCapThicknessDirection_e.swSpecifyInset);
    Log("End Cap "+(ec!=null?ec.Name:"FAILED")); if(ec==null) ok=false;
    if(ec!=null){ var ed=(EndCapFeatureData)ec.GetDefinition(); Log($"  end cap thickness={ed.Thickness/MM:F2} direction={ed.IsEndCapInward} offset={ed.OffsetDistance/MM:F2} ratio={ed.UseThicknessRatioForOffset}/{ed.ThicknessRatioForOffset} depth={ed.DepthDistance/MM:F2} chamfer={ed.UseChamferCorners}"); ec.Name="End cap1"; }

    string cfg=((Configuration)m.GetActiveConfiguration()).Name;
    ((PartDoc)m).SetMaterialPropertyName2(cfg,@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\lang\english\sldmaterials\solidworks materials.sldmat","Plain Carbon Steel");
    bool rb=m.ForceRebuild3(false);
    bodies=(object[])((PartDoc)m).GetBodies2((int)swBodyType_e.swSolidBody,true);
    var box=(double[])((PartDoc)m).GetPartBox(true); var mp=(MassProperty)m.Extension.CreateMassProperty();
    Log($"rebuild={rb} bodies={bodies?.Length} box=({(box[3]-box[0])/MM:F1} x {(box[4]-box[1])/MM:F1} x {(box[5]-box[2])/MM:F1}) vol={mp.Volume*1e6:F1} cm3 mass={mp.Mass:F2} kg");
    // feature tree
    { var f=(Feature)m.FirstFeature(); var names=new List<string>(); while(f!=null){ names.Add(f.Name+"["+f.GetTypeName2()+"]"); f=(Feature)f.GetNextFeature(); } Log("tree: "+string.Join(", ",names.Skip(names.FindIndex(x=>x.StartsWith("Origin"))))); }
    m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,true);
    Shot(Path.Combine(shotDir,"si8_1.bmp"),"*Isometric"); Shot(Path.Combine(shotDir,"si8_2.bmp"),"*Trimetric");
    // close-up of one leg end with its End Cap: select the cap body faces of the leg at the origin corner and zoom to them
    m.ShowNamedView2("*Isometric",-1); m.ViewZoomtofit2(); m.ClearSelection2(true);
    foreach(Body2 b in (object[])((PartDoc)m).GetBodies2((int)swBodyType_e.swSolidBody,true)){ var bb=(double[])b.GetBodyBox(); if(bb[1]<-D*MM+0.02 && bb[0]<0.1 && bb[2]<0.1) foreach(Face2 f in (object[])b.GetFaces()) ((Entity)f).Select4(true,null); }
    m.ViewZoomToSelection(); m.ClearSelection2(true); m.ViewZoomout(); m.ViewZoomout(); m.ViewZoomout(); m.GraphicsRedraw2(); Log("  shot si8_endcap "+Bmp(Path.Combine(shotDir,"si8_endcap.bmp")));
    m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,false);
    m.ShowNamedView2("*Isometric",-1); m.ViewZoomtofit2();
    Log("SaveAs SLDPRT "+m.Extension.SaveAs3(sldprt,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent,null,null,ref er,ref wr)+$" e={er} w={wr}");
    Log("SaveAs STEP "+m.Extension.SaveAs3(step,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent|(int)swSaveAsOptions_e.swSaveAsOptions_Copy,null,null,ref er,ref wr)+$" e={er} w={wr}");
    sw.CloseDoc(m.GetTitle());
    var r=(ModelDoc2)sw.OpenDoc6(sldprt,(int)swDocumentTypes_e.swDocPART,(int)swOpenDocOptions_e.swOpenDocOptions_Silent,"",ref er,ref wr);
    bool rb2=r.ForceRebuild3(false); var rbodies=(object[])((PartDoc)r).GetBodies2((int)swBodyType_e.swSolidBody,true);
    var rmp=(MassProperty)r.Extension.CreateMassProperty(); Log($"Reopen e={er} rebuild={rb2} bodies={rbodies?.Length} mass={rmp.Mass:F2} kg STEP={File.Exists(step)}");
    sw.CloseDoc(r.GetTitle());
    return ok?0:3;
  }
}
