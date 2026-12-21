' =============================================================================
' SOLIDWORKS 2021+ VBA MACRO TEMPLATE - HUMAN-LIKE SKETCH-FIRST MODELING
' Base scaffold for Photo-to-CAD reconstruction. Replace the example in
' BuildPartFeatures() with the part's sketch plan: one complete, fully defined
' profile sketch -> one feature; extra sketches only for out-of-profile geometry.
'
' Example below ("Karandas" reference pattern): Sketch1 on Front Plane =
' centerline + closed half profile (cone tip + body) -> Revolve1 (360 deg).
' Status of the example: Tested successfully as an equivalent C# COM port on
' SOLIDWORKS 2027 (rev 35): Sketch1 fully defined, Revolve1 without errors,
' 1 solid body, 90 x 8 x 8 mm, volume 4188.79 mm^3 = analytic value. The VBA
' module itself was not executed - check the Debug output when you run it.
' =============================================================================
Option Explicit

Private Const PI As Double = 3.14159265358979
Private Const TASK_NAME As String = "Part_01"
Private Const VERSION_TAG As String = "v001"
' Absolute path of the workspace root that contains "outputs". Leave empty to
' use the folder of this macro file.
Private Const WORKSPACE_ROOT As String = ""

Sub main()
    Dim swApp As SldWorks.SldWorks
    Dim swModel As SldWorks.ModelDoc2
    Dim swPart As SldWorks.PartDoc
    Dim swFeatMgr As SldWorks.FeatureManager
    Dim swSketchMgr As SldWorks.SketchManager
    Dim prevInputDimVal As Boolean
    Dim toggledPref As Boolean
    Dim rootDir As String
    Dim outDir As String
    Dim sldprtPath As String
    Dim stepPath As String
    Dim errStep As String

    On Error GoTo ErrHandler

    errStep = "Attach to SOLIDWORKS"
    Set swApp = Application.SldWorks
    If swApp Is Nothing Then
        Err.Raise vbObjectError + 1001, "main", "Unable to access SOLIDWORKS Application."
    End If
    Debug.Print "SOLIDWORKS " & SwYear(swApp) & " (revision " & swApp.RevisionNumber() & ")"

    ' Resolve and protect the versioned output paths before modeling
    errStep = "Prepare Versioned Output Folder"
    rootDir = WORKSPACE_ROOT
    If Len(rootDir) = 0 Then rootDir = swApp.GetCurrentMacroPathFolder()
    If Right$(rootDir, 1) = "\" Then rootDir = Left$(rootDir, Len(rootDir) - 1)
    outDir = rootDir & "\outputs\" & TASK_NAME & "\" & VERSION_TAG
    sldprtPath = outDir & "\" & TASK_NAME & "_" & VERSION_TAG & ".SLDPRT"
    stepPath = outDir & "\" & TASK_NAME & "_" & VERSION_TAG & ".STEP"
    If FileExistsSafe(sldprtPath) Or FileExistsSafe(stepPath) Then
        Err.Raise vbObjectError + 1005, "main", _
            "Version " & VERSION_TAG & " already exists. Increase VERSION_TAG - completed versions are never overwritten."
    End If

    ' Suppress interactive dimension input popup during API Smart Dimensioning
    prevInputDimVal = swApp.GetUserPreferenceToggle(swUserPreferenceToggle_e.swInputDimValOnCreate)
    swApp.SetUserPreferenceToggle swUserPreferenceToggle_e.swInputDimValOnCreate, False
    toggledPref = True

    errStep = "Create Part Document"
    Set swModel = CreatePartDocSafe(swApp)
    If swModel Is Nothing Then
        Err.Raise vbObjectError + 1002, "main", "Failed to create a new SOLIDWORKS Part document."
    End If

    Set swPart = swModel
    Set swFeatMgr = swModel.FeatureManager
    Set swSketchMgr = swModel.SketchManager

    ' MMGS display units (API values are always meters/radians)
    swModel.SetUserPreferenceIntegerValue swUserPreferenceIntegerValue_e.swUnitSystem, swUnitSystem_e.swUnitSystem_MMGS

    errStep = "Build Sketch-First Profiles and Features"
    BuildPartFeatures swModel, swFeatMgr, swSketchMgr, errStep

    ' Instructor-matching steel tone & Shaded With Edges (Tier 3 visual default)
    ApplyDefaultAppearance swApp, swModel, swPart

    errStep = "Rebuild Model"
    If Not swModel.ForceRebuild3(False) Then
        Err.Raise vbObjectError + 1003, "main", "ForceRebuild3 reported rebuild failure."
    End If

    errStep = "Verify Geometry and Feature Tree"
    VerifyPartGeometry swModel, swPart

    swModel.ShowNamedView2 "*Isometric", 7
    swModel.ViewZoomtofit2

    errStep = "Create Output Folder"
    EnsureFolderChain rootDir & "\outputs", TASK_NAME, VERSION_TAG

    errStep = "Save Native SLDPRT"
    SavePartSafe swModel, sldprtPath

    errStep = "Export Neutral STEP"
    SavePartSafe swModel, stepPath
    Debug.Print "Saved: " & sldprtPath & " | " & stepPath

Cleanup:
    If Not swApp Is Nothing And toggledPref Then
        swApp.SetUserPreferenceToggle swUserPreferenceToggle_e.swInputDimValOnCreate, prevInputDimVal
    End If
    Exit Sub

ErrHandler:
    MsgBox "SOLIDWORKS macro failed at step: " & errStep & vbCrLf & _
           "Error " & Err.Number & ": " & Err.Description, vbCritical, "CAD Automation Error"
    Resume Cleanup
End Sub

' -----------------------------------------------------------------------------
' Replace this routine with the part's sketch plan (AGENTS.md item 9).
' Example: pencil - body D8 x 80 mm with a 10 mm conical tip.
'   Sketch1 (Front Plane, axis = world X through the Origin):
'     A(0,0) tip on axis -> B(10,4) -> C(90,4) -> D(90,0) -> back to A
'     Centerline A-D = revolve axis
'     Relations: A on Origin, BC Horizontal, CD Vertical, DA Collinear to axis
'     Dimensions: D8 (diameter across the axis), body 80, tip 10
'   Revolve1: 360 deg around the centerline
' -----------------------------------------------------------------------------
Private Sub BuildPartFeatures( _
    ByVal swModel As SldWorks.ModelDoc2, _
    ByVal swFeatMgr As SldWorks.FeatureManager, _
    ByVal swSketchMgr As SldWorks.SketchManager, _
    ByRef errStep As String)

    Dim swExt As SldWorks.ModelDocExtension
    Dim swFeat As SldWorks.Feature
    Dim segAB As SldWorks.SketchSegment
    Dim segBC As SldWorks.SketchSegment
    Dim segCD As SldWorks.SketchSegment
    Dim segDA As SldWorks.SketchSegment
    Dim segAxis As SldWorks.SketchSegment
    Dim lnAB As SldWorks.SketchLine
    Dim dispDim As SldWorks.DisplayDimension
    Dim lDimErr As Long

    Set swExt = swModel.Extension

    ' --- Sketch1: complete half profile on Front Plane -------------------------
    errStep = "Sketch1 - select Front Plane"
    swModel.ClearSelection2 True
    If Not GetStandardPlane(swModel, 1).Select2(False, 0) Then
        Err.Raise vbObjectError + 2001, "BuildPartFeatures", "Could not select Front Plane."
    End If
    swSketchMgr.InsertSketch True

    errStep = "Sketch1 - draw half profile and axis"
    Set segAB = swSketchMgr.CreateLine(0#, 0#, 0#, MM(10), MM(4), 0#)       ' cone tip
    Set segBC = swSketchMgr.CreateLine(MM(10), MM(4), 0#, MM(90), MM(4), 0#) ' body
    Set segCD = swSketchMgr.CreateLine(MM(90), MM(4), 0#, MM(90), 0#, 0#)   ' end face
    Set segDA = swSketchMgr.CreateLine(MM(90), 0#, 0#, 0#, 0#, 0#)          ' closes on axis
    Set segAxis = swSketchMgr.CreateCenterLine(0#, 0#, 0#, MM(90), 0#, 0#)  ' revolve axis
    If segAB Is Nothing Or segBC Is Nothing Or segCD Is Nothing Or segDA Is Nothing Or segAxis Is Nothing Then
        Err.Raise vbObjectError + 2002, "BuildPartFeatures", "Sketch1 entity creation failed."
    End If
    Set lnAB = segAB

    errStep = "Sketch1 - relations"
    swModel.ClearSelection2 True
    lnAB.GetStartPoint2().Select4 False, Nothing
    swExt.SelectByID2 "", "EXTSKETCHPOINT", 0#, 0#, 0#, True, 0, Nothing, 0
    swModel.SketchAddConstraints "sgCOINCIDENT"
    AddRelation swModel, "sgHORIZONTAL2D", segBC
    AddRelation swModel, "sgVERTICAL2D", segCD
    AddRelation swModel, "sgCOLINEAR", segDA, segAxis

    errStep = "Sketch1 - Smart Dimensions"
    ' Body length 80 mm
    swModel.ClearSelection2 True
    segBC.Select4 False, Nothing
    ApplyDimValue swModel.AddDimension2(MM(50), MM(12), 0#), MM(80), "body length"

    ' Diameter 8 mm (D8): axis centerline + profile line -> diametric (doubled) dimension.
    ' Tested on SOLIDWORKS 2027: AddSpecificDimension(swDiametricLinearDimension) gives a true
    ' diameter (D) dimension; AddDimension2 / AddSymmetricDimension give a radius instead.
    swModel.ClearSelection2 True
    segAxis.Select4 False, Nothing
    segBC.Select4 True, Nothing
    Set dispDim = swModel.Extension.AddSpecificDimension(MM(50), MM(-10), 0#, swDimensionType_e.swDiametricLinearDimension, lDimErr)
    If Not dispDim Is Nothing Then
        ApplyDimValue dispDim, MM(8), "diameter (D8)"
    Else
        Debug.Print "Note: diametric dimension failed (err " & lDimErr & "); falling back to R4 (= D8)."
        swModel.ClearSelection2 True
        segAxis.Select4 False, Nothing
        segBC.Select4 True, Nothing
        Set dispDim = swModel.AddDimension2(MM(50), MM(-10), 0#)
        If dispDim Is Nothing Then Err.Raise vbObjectError + 2003, "BuildPartFeatures", "Diameter dimension failed."
        ApplyDimValue dispDim, MM(4), "radius"
    End If

    ' Tip length 10 mm: horizontal distance between A and B
    swModel.ClearSelection2 True
    lnAB.GetStartPoint2().Select4 False, Nothing
    lnAB.GetEndPoint2().Select4 True, Nothing
    ApplyDimValue swModel.AddHorizontalDimension2(MM(5), MM(-6), 0#), MM(10), "tip length"

    ReportSketchStatus swSketchMgr, "Sketch1"
    swSketchMgr.InsertSketch True

    ' --- Revolve1 ---------------------------------------------------------------
    errStep = "Revolve1"
    swModel.ClearSelection2 True
    swModel.FeatureByPositionReverse(0).Select2 False, 0
    Set swFeat = swFeatMgr.FeatureRevolve2( _
        True, True, False, False, False, False, _
        swEndConditions_e.swEndCondBlind, swEndConditions_e.swEndCondBlind, _
        2# * PI, 0#, _
        False, False, 0#, 0#, _
        0, 0#, 0#, _
        True, True, True)
    If swFeat Is Nothing Then Err.Raise vbObjectError + 2004, "BuildPartFeatures", "Revolve1 failed."

    ' --- Out-of-profile geometry (keyways, cross holes, lugs) goes here as -----
    ' --- Plane/face -> SketchN -> Cut-Extrude/Boss-Extrude, never as carving. --
End Sub

' -----------------------------------------------------------------------------
' Helper: Unit conversions (SOLIDWORKS API uses meters & radians)
' -----------------------------------------------------------------------------
Private Function MM(ByVal millimeters As Double) As Double
    MM = millimeters * 0.001
End Function

Private Function DegToRad(ByVal degrees As Double) As Double
    DegToRad = degrees * (PI / 180#)
End Function

' -----------------------------------------------------------------------------
' Helper: SOLIDWORKS year from revision (29 = 2021 ... 35 = 2027; year = major + 1992)
' -----------------------------------------------------------------------------
Private Function SwYear(ByVal swApp As SldWorks.SldWorks) As Long
    SwYear = CLng(Val(Split(swApp.RevisionNumber(), ".")(0))) + 1992
End Function

' -----------------------------------------------------------------------------
' Helper: Standard plane by order, independent of UI language
' (1 = Front, 2 = Top, 3 = Right)
' -----------------------------------------------------------------------------
Private Function GetStandardPlane(ByVal swModel As SldWorks.ModelDoc2, ByVal index As Long) As SldWorks.Feature
    Dim f As SldWorks.Feature
    Dim n As Long
    Set f = swModel.FirstFeature()
    Do While Not f Is Nothing
        If f.GetTypeName2() = "RefPlane" Then
            n = n + 1
            If n = index Then
                Set GetStandardPlane = f
                Exit Function
            End If
        End If
        Set f = f.GetNextFeature()
    Loop
    Err.Raise vbObjectError + 2101, "GetStandardPlane", "Standard plane " & index & " not found."
End Function

' -----------------------------------------------------------------------------
' Helper: Apply a sketch relation to one or two sketch segments
' -----------------------------------------------------------------------------
Private Sub AddRelation(ByVal swModel As SldWorks.ModelDoc2, ByVal relation As String, _
                        ByVal seg1 As SldWorks.SketchSegment, Optional ByVal seg2 As SldWorks.SketchSegment = Nothing)
    swModel.ClearSelection2 True
    seg1.Select4 False, Nothing
    If Not seg2 Is Nothing Then seg2.Select4 True, Nothing
    swModel.SketchAddConstraints relation
    swModel.ClearSelection2 True
End Sub

' -----------------------------------------------------------------------------
' Helper: Set a Smart Dimension value (meters) with status check
' -----------------------------------------------------------------------------
Private Sub ApplyDimValue(ByVal dispDim As SldWorks.DisplayDimension, ByVal targetMeters As Double, ByVal label As String)
    Dim swDim As SldWorks.Dimension
    Dim setStatus As Long
    If dispDim Is Nothing Then
        Err.Raise vbObjectError + 3002, "ApplyDimValue", "Dimension '" & label & "' was not created."
    End If
    Set swDim = dispDim.GetDimension2(0)
    setStatus = swDim.SetSystemValue3(targetMeters, swSetValueInConfiguration_e.swSetValue_InThisConfiguration, Empty)
    If setStatus <> swSetValueReturnStatus_e.swSetValue_Successful Then
        Err.Raise vbObjectError + 3004, "ApplyDimValue", "SetSystemValue3 failed for '" & label & "' (status " & setStatus & ")."
    End If
End Sub

' -----------------------------------------------------------------------------
' Helper: Report whether the active sketch is fully defined (black)
' -----------------------------------------------------------------------------
Private Sub ReportSketchStatus(ByVal swSketchMgr As SldWorks.SketchManager, ByVal sketchLabel As String)
    Dim st As Long
    st = swSketchMgr.ActiveSketch.GetConstrainedStatus()
    If st = swConstrainedStatus_e.swFullyConstrained Then
        Debug.Print sketchLabel & ": fully defined"
    Else
        Debug.Print sketchLabel & ": NOT fully defined (status " & st & ") - add relations/dimensions"
    End If
End Sub

' -----------------------------------------------------------------------------
' Helper: Check if a file path exists safely
' -----------------------------------------------------------------------------
Private Function FileExistsSafe(ByVal filePath As String) As Boolean
    On Error Resume Next
    If Len(Trim$(filePath)) = 0 Then
        FileExistsSafe = False
    Else
        FileExistsSafe = (Len(Dir$(filePath)) > 0)
    End If
End Function

' -----------------------------------------------------------------------------
' Helper: Create Part via NewDocument with version-aware template resolution
' -----------------------------------------------------------------------------
Private Function CreatePartDocSafe(ByVal swApp As SldWorks.SldWorks) As SldWorks.ModelDoc2
    Dim tmpl As String
    Dim docLocations As String
    Dim folders() As String
    Dim i As Long
    Dim candidate As String

    ' 1. Configured default Part template
    tmpl = swApp.GetUserPreferenceStringValue(swUserPreferenceStringValue_e.swDefaultTemplatePart)
    If FileExistsSafe(tmpl) Then
        Set CreatePartDocSafe = swApp.NewDocument(tmpl, 0, 0, 0)
        Exit Function
    End If

    ' 1b. Template SOLIDWORKS itself resolves (works when the preference is empty)
    tmpl = swApp.GetDocumentTemplate(swDocumentTypes_e.swDocPART, "", 0, 0#, 0#)
    If FileExistsSafe(tmpl) Then
        Set CreatePartDocSafe = swApp.NewDocument(tmpl, 0, 0, 0)
        Exit Function
    End If

    ' 2. Configured Document Templates folder(s) (semicolon-separated)
    docLocations = swApp.GetUserPreferenceStringValue(swUserPreferenceStringValue_e.swFileLocationsDocumentTemplates)
    If Len(docLocations) > 0 Then
        folders = Split(docLocations, ";")
        For i = LBound(folders) To UBound(folders)
            candidate = Trim$(folders(i))
            If Len(candidate) > 0 Then
                If Right$(candidate, 1) <> "\" Then candidate = candidate & "\"
                If FileExistsSafe(candidate & "Part.prtdot") Then
                    Set CreatePartDocSafe = swApp.NewDocument(candidate & "Part.prtdot", 0, 0, 0)
                    Exit Function
                End If
            End If
        Next i
    End If

    ' 3. Year-specific ProgramData template, then the Tutorial template
    candidate = Environ$("ALLUSERSPROFILE") & "\SOLIDWORKS\SOLIDWORKS " & SwYear(swApp) & "\templates\Part.prtdot"
    If FileExistsSafe(candidate) Then
        Set CreatePartDocSafe = swApp.NewDocument(candidate, 0, 0, 0)
        Exit Function
    End If

    candidate = swApp.GetExecutablePath() & "\lang\english\Tutorial\part.prtdot"
    If FileExistsSafe(candidate) Then
        Set CreatePartDocSafe = swApp.NewDocument(candidate, 0, 0, 0)
        Exit Function
    End If

    Err.Raise vbObjectError + 1004, "CreatePartDocSafe", _
        "No valid SOLIDWORKS Part template (.prtdot) found. Configure Tools > Options > Default Templates."
End Function

' -----------------------------------------------------------------------------
' Helper: Verify feature errors, tree, solid bodies, bounding box, and volume
' -----------------------------------------------------------------------------
Private Sub VerifyPartGeometry(ByVal swModel As SldWorks.ModelDoc2, ByVal swPart As SldWorks.PartDoc)
    Dim vBodies As Variant
    Dim vBox As Variant
    Dim vMass As Variant
    Dim massStatus As Long
    Dim bodyCount As Long
    Dim dx As Double, dy As Double, dz As Double
    Dim f As SldWorks.Feature
    Dim isWarning As Boolean
    Dim errCode As Long

    ' Feature tree audit: every feature listed; any feature error stops the run
    Set f = swModel.FirstFeature()
    Do While Not f Is Nothing
        errCode = f.GetErrorCode2(isWarning)
        Debug.Print "Tree: " & f.Name & " [" & f.GetTypeName2() & "]"
        If errCode <> 0 And Not isWarning Then
            Err.Raise vbObjectError + 4002, "VerifyPartGeometry", "Feature '" & f.Name & "' has rebuild error " & errCode & "."
        End If
        Set f = f.GetNextFeature()
    Loop

    vBodies = swPart.GetBodies2(swBodyType_e.swSolidBody, True)
    If IsEmpty(vBodies) Then
        Err.Raise vbObjectError + 4001, "VerifyPartGeometry", "Model has 0 solid bodies."
    End If
    bodyCount = UBound(vBodies) - LBound(vBodies) + 1
    If bodyCount <> 1 Then
        MsgBox "Warning: Solid body count is " & bodyCount & " (expected 1 for a single-body part).", vbExclamation
    End If

    vBox = swPart.GetPartBox(True)
    dx = (vBox(3) - vBox(0)) * 1000#
    dy = (vBox(4) - vBox(1)) * 1000#
    dz = (vBox(5) - vBox(2)) * 1000#

    vMass = swModel.Extension.GetMassProperties2(1, massStatus, False)
    Debug.Print "Bodies: " & bodyCount & " | BBox (mm): " & Format(dx, "0.00") & " x " & Format(dy, "0.00") & " x " & Format(dz, "0.00")
    If massStatus = 0 And Not IsEmpty(vMass) Then
        Debug.Print "Volume (cm^3): " & Format(vMass(3) * 1000000#, "0.000")
    Else
        Debug.Print "Mass properties calculation returned status: " & massStatus
    End If
End Sub

' -----------------------------------------------------------------------------
' Helper: Create outputs\Part_XX\vNNN folder hierarchy safely in native VBA
' -----------------------------------------------------------------------------
Private Sub EnsureFolderChain(ByVal outputsRoot As String, ByVal taskFolder As String, ByVal versionFolder As String)
    Dim p1 As String, p2 As String, p3 As String
    p1 = outputsRoot
    p2 = p1 & "\" & taskFolder
    p3 = p2 & "\" & versionFolder
    If Len(Dir$(p1, vbDirectory)) = 0 Then MkDir p1
    If Len(Dir$(p2, vbDirectory)) = 0 Then MkDir p2
    If Len(Dir$(p3, vbDirectory)) = 0 Then MkDir p3
End Sub

' -----------------------------------------------------------------------------
' Helper: Save part or export STEP using SaveAs3 with explicit error checking
' -----------------------------------------------------------------------------
Private Sub SavePartSafe(ByVal swModel As SldWorks.ModelDoc2, ByVal filePath As String)
    Dim errs As Long, warns As Long
    Dim ok As Boolean

    ok = swModel.Extension.SaveAs3( _
        filePath, _
        swSaveAsVersion_e.swSaveAsCurrentVersion, _
        swSaveAsOptions_e.swSaveAsOptions_Silent, _
        Nothing, Nothing, errs, warns)

    If Not ok Then
        Err.Raise vbObjectError + 5001, "SavePartSafe", "Save failed (errors=" & errs & ", warnings=" & warns & ") at: " & filePath
    End If
End Sub

' -----------------------------------------------------------------------------
' Helper: Apply Plain Carbon Steel + Shaded With Edges when available (Tier 3)
' -----------------------------------------------------------------------------
Private Sub ApplyDefaultAppearance(ByVal swApp As SldWorks.SldWorks, ByVal swModel As SldWorks.ModelDoc2, ByVal swPart As SldWorks.PartDoc)
    On Error Resume Next
    Dim exeDir As String
    Dim matDb As String
    Dim mv As SldWorks.ModelView
    exeDir = swApp.GetExecutablePath()
    If Len(exeDir) > 0 And Right$(exeDir, 1) <> "\" Then exeDir = exeDir & "\"
    matDb = exeDir & "lang\english\sldmaterials\solidworks materials.sldmat"
    If FileExistsSafe(matDb) Then
        swPart.SetMaterialPropertyName2 "", matDb, "Plain Carbon Steel"
    End If
    Set mv = swModel.ActiveView
    If Not mv Is Nothing Then
        mv.DisplayMode = swViewDisplayMode_e.swViewDisplayMode_ShadedWithEdges
    End If
    On Error GoTo 0
End Sub
