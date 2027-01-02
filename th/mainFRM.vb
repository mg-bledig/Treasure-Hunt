Imports DxVBLibA
Imports Microsoft.VisualBasic
Imports Microsoft.VisualBasic.CompilerServices
Imports QuartzTypeLib
Imports System
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Windows.Forms
Imports System.Net
Imports System.Security.Authentication
Imports System.Text
Imports System.Globalization
Imports System.IO
Imports System.Collections.Generic
Imports BPCSharedComponent.Input
Imports SharpDX.DirectInput



Namespace th
    Public Class mainFRM
        Inherits Form
        ' Methods
        Public Sub New()
            AddHandler MyBase.Load, New EventHandler(AddressOf Me.mainFRM_Load)
            AddHandler MyBase.Closed, New EventHandler(AddressOf Me.mainFRM_Closed)
            Me.PassageSound = New DirectSoundSecondaryBuffer8(5 - 1) {}
            Me.DoorSound = New DirectSoundSecondaryBuffer8(5 - 1) {}
            'Me.grid = New Short(1  - 1, 1  - 1) {}
            'Me.BGrid = New Short(1  - 1, 1  - 1) {}
            'Me.CGrid = New Single(1  - 1, 1  - 1) {}
            Me.Weapons = New String(8 - 1) {}
            Me.C = New Single(6 - 1) {}
            Me.InitializeComponent()
        End Sub

        ' Used to hard-disable or re-enable the game loop.
        ' This is necessary when requesting input because the acquired keyboard object will throw when the input box pops up, causing the game to hang.
        ' It will also prevent the game from treating keys in this box as game actions.
        Private Sub disableGameLoop()
            Timer1.Enabled = False
            SuspendElapsedTiming()
        End Sub

        Private Sub enableGameLoop()
            Timer1.Enabled = True
        End Sub

        Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
            System.Diagnostics.Debug.WriteLine("timer: tick")
            updateFrame()
        End Sub

        Private Sub waitForSpaceOrEnter()
            Do While Not (DXInput.isKeyHeldDown(SharpDX.DirectInput.Key.Return) Or DXInput.isKeyHeldDown(SharpDX.DirectInput.Key.Space))
                Application.DoEvents()
            Loop
        End Sub

        Private Sub sayDepth()
            If keyDownDisabled() Then
                Exit Sub
            End If
            Me.NStop = False
            Me.NNumber.Stop()
            Me.VoiceNumber(Me.WDepth)
            If Me.NStop Then
                Exit Sub
            End If
            Me.NumWait()
            If Me.NStop Then
                Exit Sub
            End If
            Me.NLS((DXSound.string_0 & "\ntfeet.wav"), False)
            Me.NStop = True
        End Sub

        Private Sub sayNumAlert()
            If keyDownDisabled() Then
                Exit Sub
            End If
            Me.NStop = False
            Me.NNumber.Stop()
            Me.VoiceNumber(Me.NumAlert)
            Me.NStop = True
        End Sub

        Private Sub sayHealth()
            If keyDownDisabled() Then
                Exit Sub
            End If
            Me.NStop = False
            Me.NNumber.Stop()
            If Me.UnlimitedHealth Then
                Me.NLS((DXSound.string_0 & "\nunlimited.wav"), False)
                Me.NStop = True
            Else
                Me.VoiceNumber(Me.h)
                Me.NStop = True
            End If
        End Sub

        Private Sub pauseOrUnpauseGame()
            If Me.IsInPauseState Then
                Me.UnmuteSounds()
                Me.IsInPauseState = False
                SuspendElapsedTiming()
                THConstVars.CannotDoKeydown = False
            ElseIf Not THConstVars.CannotDoKeydown Then
                Me.MuteSounds()
                Me.IsInPauseState = True
                SuspendElapsedTiming()
                THConstVars.CannotDoKeydown = True
                DXSound.PlaySound(Me.GetSound, True, False, False, 0, 0, "", False)
            End If
        End Sub

        Private Sub changeMusicVolume(action As VolumeAction)
            Select Case action
                Case VolumeAction.up
                    If ((Me.BackgroundSound.GetVolume + 200) > 0) Then
                        Me.BackgroundSound.SetVolume(0)
                    Else
                        Me.BackgroundSound.SetVolume(Me.BackgroundSound.GetVolume + 200)
                    End If
                    Exit Select
                Case VolumeAction.down
                    If ((Me.BackgroundSound.GetVolume - 200) < -10000) Then
                        Me.BackgroundSound.SetVolume(-10000)
                    Else
                        Me.BackgroundSound.SetVolume(Me.BackgroundSound.GetVolume - 200)
                    End If
                    Exit Select
                Case VolumeAction.mute
                    Me.BackgroundSound.SetVolume(-10000)
                    Exit Select
                Case VolumeAction.unmute
                    Me.BackgroundSound.SetVolume(0)
                    Exit Select
            End Select
            Me.DuelSound.SetVolume(Me.BackgroundSound.GetVolume)
            If Me.IsFightingLast Then
                Me.FinalDuelSound.SetVolume(Me.BackgroundSound.GetVolume)
            End If
            Interaction.SaveSetting(Addendums.AppTitle, "Config", "Vol", Conversions.ToString(Me.BackgroundSound.GetVolume))
            Me.V = (Me.BackgroundSound.GetVolume)
        End Sub

        Private Function canTakeStep() As Boolean
            If Not movedInLastTick Then
                Return True
            End If
            If If(Not inMindOfGuard(), Not (Footstep1Sound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING Or Footstep2Sound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING Or WallCrashSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING), Not CFootstepSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING) Then
                Return True
            End If
            Return False
        End Function

        Private Function canSwim(flagToCheck As Boolean) As Boolean
            ' If flagToCheck is false, this command has been issued for the first time and we can go ahead and execute it.
            If Not flagToCheck Then
                Return True
            End If
            If Not SwimSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING And Not WallCrashSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING Then
                Return True
            End If
            Return False
        End Function

        Public Sub AllThingReplace(ByRef X As Integer, ByRef Y As Integer, ByRef Thing As Integer)
            Me.ThingReplace(X, Y, Thing)
            Me.BThingReplace(X, Y, Thing)
        End Sub

        Private Sub Bomb()
            If (Me.bombs > 0) Then
                If Not Me.UnlimitedBullets Then
                    Me.bombs = ((Me.bombs - 1))
                End If
                Me.DisNeedle = 1
                needleTracker = 0
                Dim bCloseFirst As Boolean = True
                Dim bLoopSound As Boolean = False
                Dim performEffects As Boolean = False
                Dim x As Integer = 0
                Dim y As Integer = 0
                Dim dVolume As String = ""
                Dim waitTillDone As Boolean = False
                DXSound.PlaySound(Me.NeedleLaunchSound, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
                Me.IsLaunchingNeedle = True
                THConstVars.CannotDoKeydown = True
            End If
        End Sub

        Public Sub BThingReplace(ByRef X As Integer, ByRef Y As Integer, ByRef Thing As Integer)
            Me.BGrid(X, Y) = Thing
        End Sub

        Private Sub BuildWalls()
            Dim num As Integer
            Dim num2 As Integer
            Dim x As Integer = Me.x
            num = 1
            Dim iTemp As Integer
            For iTemp = 131 To 399
                Me.Grid(iTemp, 131) = Me.Wall
                Me.Grid(iTemp, 129) = Me.Wall
            Next

            System.Diagnostics.Debug.WriteLine("in buildwalls")
            Do While (num <= x)
                Me.Grid(num, 1) = Me.Wall
                Me.Grid(num, CInt(Math.Round(Conversion.Int(CDbl((CDbl(Me.y) / 4)))))) = 0
                Me.Grid(num, CInt(Math.Round(CDbl((Conversion.Int(CDbl((CDbl(Me.y) / 4))) + 1))))) = Me.Wall
                Application.DoEvents()
                num = ((num + 1))
            Loop
            Dim num4 As Integer = Me.x
            num = 1
            Do While (num <= num4)
                System.Diagnostics.Debug.WriteLine("Integer second loop")
                Me.Grid(num, Me.y) = Me.Wall
                Application.DoEvents()
                num = ((num + 1))
            Loop
            num = 1
            Do
                Me.Grid(num, &H69) = Me.Wall
                Application.DoEvents()
                num = ((num + 1))
            Loop While (num <= 50)
            System.Diagnostics.Debug.WriteLine("after third loop")
            Me.Grid(30, &H65) = Me.ClosedDoor
            Me.Grid(2, &H69) = Me.ClosedDoor
            Me.Grid(50, &H66) = Me.Wall
            Me.Grid(50, &H67) = Me.Wall
            Me.Grid(50, &H68) = Me.Wall
            Me.Grid(&H2F, &H69) = Me.ClosedDoor
            num = &H69
            Do While True
                System.Diagnostics.Debug.WriteLine("Planting wall at 5," & num)
                Me.Grid(5, num) = Me.Wall
                If (num = 180) Then
                    num2 = 1
                    Do
                        Me.Grid(num2, num) = Me.Wall
                        num2 = ((num2 + 1))
                    Loop While (num2 <= 5)
                End If
                Application.DoEvents()
                num = ((num + 1))
                If (num > 180) Then
                    Me.Grid(5, &H86) = Me.ClosedDoor
                    Me.Grid(5, &HB2) = Me.ClosedDoor
                    num = 5
                    Do
                        Me.Grid(num, &HB0) = Me.Wall
                        Me.Grid(num, 180) = Me.Wall
                        Application.DoEvents()
                        num = ((num + 1))
                    Loop While (num <= &H2D)
                    System.Diagnostics.Debug.WriteLine("After 180 loop")
                    num = &H69
                    Exit Do
                End If
            Loop
Label_0269:
            System.Diagnostics.Debug.WriteLine("label Label_0269")
            Me.Grid(&H2D, num) = Me.Wall
            Me.Grid(&H30, num) = Me.Wall
            If (num = 180) Then
                Me.Grid(&H2E, num) = Me.Wall
                Me.Grid(&H2F, num) = Me.Wall
            End If
            Application.DoEvents()
            num = ((num + 1))
            If (num > 180) Then
                System.Diagnostics.Debug.WriteLine("num > 180")
                Me.Grid(&H2D, &H86) = Me.ClosedDoor
                Me.Grid(&H2D, &HB2) = Me.ClosedDoor
                Me.Grid(&H30, 130) = Me.ClosedDoor
                num = 5
                Do
                    Me.Grid(num, &H83) = Me.Wall
                    Me.Grid(num, &H87) = Me.Wall
                    Application.DoEvents()
                    num = ((num + 1))
                Loop While (num <= &H2D)
                num = &H87
                Do
                    Me.Grid(20, num) = Me.Wall
                    Me.Grid(&H18, num) = Me.Wall
                    Application.DoEvents()
                    num = ((num + 1))
                Loop While (num <= &HB0)
                num = &H15
                Do
                    Me.Grid(num, &HB0) = Me.PassageMarker
                    Me.Grid(num, &H87) = Me.PassageMarker
                    num = ((num + 1))
                Loop While (num <= &H17)
                num = &H31
                System.Diagnostics.Debug.WriteLine("Done num > 180 at label Label_0269")
            Else
                System.Diagnostics.Debug.WriteLine("num Not > 180, going to Label_0269")
                GoTo Label_0269
            End If
Label_03DE:
            System.Diagnostics.Debug.WriteLine("Label_03DE")
            Me.Grid(num, &H80) = Me.Wall
            Me.Grid(num, &H84) = Me.Wall
            If (num = 130) Then
                num2 = &H80
                Do
                    Me.Grid(num, num2) = Me.Wall
                    num2 = ((num2 + 1))
                Loop While (num2 <= &H84)
            End If
            Application.DoEvents()
            num = ((num + 1))
            If (num > 130) Then
                System.Diagnostics.Debug.WriteLine("num > 130")
                num = &H84
            Else
                System.Diagnostics.Debug.WriteLine("num Not > 130, going to Label_03DE")
                GoTo Label_03DE
            End If
            Do While True
                If (num = &H84) Then
                    num2 = &H7F
                    Do
                        Me.Grid(num2, num) = Me.PassageMarker
                        num2 = ((num2 + 1))
                    Loop While (num2 <= &H81)
                End If
                Me.Grid(&H7E, num) = Me.Wall
                Me.Grid(130, num) = Me.Wall
                If (num = &HAC) Then
                    num2 = &H7E
                    Do
                        Me.Grid(num2, num) = Me.Wall
                        num2 = ((num2 + 1))
                    Loop While (num2 <= 130)
                End If
                Application.DoEvents()
                num = ((num + 1))
                System.Diagnostics.Debug.WriteLine("Made it to If (num > &HAC) Then, with num = " & num)
                If (num > &HAC) Then
                    Me.Grid(130, 170) = Me.ClosedDoor
                    num = 130
                    Me.Grid(130, (num - 1)) = Me.Wall
                    Me.Grid(&H83, (num - 1)) = Me.Wall
                    Me.Grid(&H84, (num - 1)) = Me.Wall
                    Me.Grid(130, num) = Me.ClosedDoor
                    Exit Do
                End If
            Loop
            System.Diagnostics.Debug.WriteLine("After outer loop")
Label_05FF:
            Me.Grid(num, &HA8) = Me.Wall
            Me.Grid(num, &HAC) = Me.Wall
            If (num = 190) Then
                num2 = &HA9
                Do
                    Me.Grid(num, num2) = Me.Wall
                    num2 = ((num2 + 1))
                Loop While (num2 <= &HAB)
            End If
            Application.DoEvents()
            num = ((num + 1))
            If (num > 190) Then
                Me.Grid(&H84, &HA9) = Me.PassageMarker
                Me.Grid(&H84, 170) = Me.PassageMarker
                Me.Grid(&H84, &HAB) = Me.PassageMarker
                Me.Grid(&H83, &HAC) = Me.PassageMarker
                Me.Grid(&H83, &HA8) = Me.PassageMarker
                num = 130
            Else
                GoTo Label_05FF
            End If
Label_074E:
            If (num <> &H83) Then
                Me.Grid(num, 180) = Me.Wall
            End If
            Me.Grid(num, &HB6) = Me.Wall
            Select Case num
                Case 130
                    Me.Grid(num, &HB5) = Me.Wall
                    Exit Select
                Case 200
                    Me.Grid(num, &HB5) = Me.Wall
                    Exit Select
            End Select
            Application.DoEvents()
            num = ((num + 1))
            If (num > 200) Then
                Me.Grid(170, &HB6) = Me.ClosedDoor
                num = &HB6
            Else
                GoTo Label_074E
            End If
Label_07AB:
            Me.Grid(&HA9, num) = Me.Wall
            Me.Grid(&HAB, num) = Me.Wall
            If (num = 230) Then
                Me.Grid(170, num) = Me.Wall
            End If
            Application.DoEvents()
            num = ((num + 1))
            If (num > 230) Then
                Me.Grid(&HAB, 200) = Me.ClosedDoor
                num = &HAB
            Else
                GoTo Label_07AB
            End If
Label_0833:
            Me.Grid(num, &HC7) = Me.Wall
            Me.Grid(num, &HC9) = Me.Wall
            If (num = 220) Then
                Me.Grid(num, 200) = Me.Wall
            End If
            Application.DoEvents()
            num = ((num + 1))
            If (num > 220) Then
                Me.Grid(&HD7, &HC7) = Me.ClosedDoor
                num = &HA8
            Else
                GoTo Label_0833
            End If
Label_08D2:
            Me.Grid(&HD6, num) = Me.Wall
            Me.Grid(&HD9, num) = Me.Wall
            If (num = &HA8) Then
                Me.Grid(&HD7, num) = Me.Wall
                Me.Grid(&HD8, num) = Me.Wall
            End If
            Application.DoEvents()
            num = ((num + 1))
            If (num > &HC7) Then
                Me.Grid(&HD6, 170) = Me.ClosedDoor
                num = 190
                Do
                    Me.Grid(num, &HA8) = Me.Wall
                    Me.Grid(num, &HAC) = Me.Wall
                    Application.DoEvents()
                    num = ((num + 1))
                Loop While (num <= &HD6)
                Me.Grid(190, 170) = Me.ClosedDoor
                Me.Grid(&HD9, 170) = Me.ClosedDoor
                num = &HD9
            Else
                GoTo Label_08D2
            End If
Label_0A07:
            Me.Grid(num, &HA8) = Me.Wall
            Me.Grid(num, &HAC) = Me.Wall
            If (num = 300) Then
                Me.Grid(num, &HA9) = Me.Wall
                Me.Grid(num, 170) = Me.Wall
                Me.Grid(num, &HAB) = Me.Wall
            End If
            Application.DoEvents()
            num = ((num + 1))
            If (num > 300) Then
                Me.Grid(&H83, 180) = Me.ClosedDoor
                Me.Grid(230, &HAC) = Me.LockedDoor
                num = &HAC
            Else
                GoTo Label_0A07
            End If
Label_0ABF:
            Me.Grid(220, num) = Me.Wall
            Me.Grid(270, num) = Me.Wall
            If (num = 230) Then
                num2 = 220
                Do
                    Me.Grid(num2, num) = Me.Wall
                    num2 = ((num2 + 1))
                Loop While (num2 <= 270)
            End If
            Application.DoEvents()
            num = ((num + 1))
            If (num > 230) Then
                Me.Grid(&HDD, &HAD) = Me.Reflector
                Me.Grid(&H10D, &HAD) = Me.Missile
                Me.Grid(&HDD, &HE5) = Me.Laser
                Me.Grid(&H10D, &HE5) = Me.controler
                Me.Grid(170, 230) = Me.ClosedDoor
                num = 230
            Else
                GoTo Label_0ABF
            End If
Label_0BB3:
            Me.Grid(&HA9, num) = Me.Wall
            Me.Grid(&HAB, num) = Me.Wall
            If (num = 330) Then
                Me.Grid(170, num) = Me.Wall
            End If
            Application.DoEvents()
            num = ((num + 1))
            If (num > 330) Then
                Me.Grid(&HAB, 300) = Me.ClosedDoor
                num = &HAB
            Else
                GoTo Label_0BB3
            End If
Label_0C6C:
            Me.Grid(num, &H12A) = Me.Wall
            Me.Grid(num, &H12E) = Me.Wall
            If (num = 400) Then
                Me.Grid(num, &H12B) = Me.Wall
                Me.Grid(num, 300) = Me.Wall
                Me.Grid(num, &H12D) = Me.Wall
            End If
            Application.DoEvents()
            num = ((num + 1))
            If (num > 400) Then
                Me.Grid(&HAB, 320) = Me.ClosedDoor
                num = &HAB
            Else
                GoTo Label_0C6C
            End If
Label_0CFA:
            Me.Grid(num, &H13F) = Me.Wall
            Me.Grid(num, &H141) = Me.Wall
            If (num = 400) Then
                Me.Grid(num, 320) = Me.Wall
            End If
            Application.DoEvents()
            num = ((num + 1))
            If (num > 400) Then
                Me.Grid(330, &H141) = Me.LockedDoor
                num = &H141
                Do
                    Me.Grid(310, num) = Me.Wall
                    Application.DoEvents()
                    num = ((num + 1))
                Loop While (num <= 400)
                num = 180
                Do
                    Me.Grid(&H2A, num) = Me.Wall
                    Me.Grid(&H30, num) = Me.Wall
                    Application.DoEvents()
                    num = ((num + 1))
                Loop While (num <= 190)
                num = &H2A
                Do
                    Me.Grid(num, 180) = Me.Wall
                    Me.Grid(num, 190) = Me.Wall
                    Application.DoEvents()
                    num = ((num + 1))
                Loop While (num <= &H30)
                Me.Grid(&H2E, 180) = Me.LockedDoor
                Dim y As Integer = Me.y
                num = 1
                Do While (num <= y)
                    Me.Grid(1, num) = Me.Wall
                    Me.Grid(Me.x, num) = Me.Wall
                    Application.DoEvents()
                    num = ((num + 1))
                Loop
            Else
                GoTo Label_0CFA
            End If
        End Sub

        Private Sub BuyAmunition()
            If keyDownDisabled() Then
                Exit Sub
            End If
            Try
                If (Me.Weapons(Me.WPos) <> "control") Then
                    disableGameLoop()
                    Me.NStop = False
                    Dim nWait As Boolean = False
                    Me.NLS((DXSound.string_0 & "\nbuyamunition1.wav"), nWait)
                    Dim inputStr As String = Interaction.InputBox("Amount:", "Buy Amunition", "", -1, -1)
                    If (inputStr = "") Then
                        Me.NStop = True
                    Else
                        Dim num2 As Long
                        Dim num As Integer = (Math.Round(Conversion.Val(inputStr)))
                        If ((num * 5) > Me.Points) Then
                            nWait = True
                            Me.NLS((DXSound.string_0 & "\nbuyamunition2.wav"), nWait)
                            If Me.NStop Then
                                Return
                            End If
                            num2 = num
                            Me.VoiceNumber(num2)
                            num = (num2)
                            Me.NumWait()

                            If Me.NStop Then
                                Return
                            End If
                            nWait = False
                            Me.NLS((DXSound.string_0 & "\nbuyamunition3.wav"), nWait)
                        Else
                            Me.Points = (Me.Points - (num * 5))
                            Select Case Strings.LCase(Me.Weapons(Me.WPos))
                                Case "gun"
                                    Me.Bullets = ((Me.Bullets + (num * 10)))
                                    Exit Select
                                Case "sword"
                                    Me.Swrd = ((Me.Swrd + num))
                                    Exit Select
                                Case "bombs"
                                    Me.bombs = ((Me.bombs + num))
                                    Exit Select
                                Case "laser"
                                    Me.ALaser = ((Me.ALaser + num))
                                    Exit Select
                                Case "gmissile"
                                    Me.short_2 = ((Me.short_2 + num))
                                    Exit Select
                                Case "reflector"
                                    Me.short_3 = ((Me.short_3 + num))
                                    Exit Select
                            End Select
                            nWait = True
                            Me.NLS((DXSound.string_0 & "\nbuyamunition4.wav"), nWait)
                            If Me.NStop Then
                                Return
                            End If
                            num2 = num
                            Me.VoiceNumber(num2)
                            num = (num2)
                            Me.NumWait()

                            If Me.NStop Then
                                Return
                            End If
                            nWait = False
                            Me.NLS((DXSound.string_0 & "\nbuyamunition5.wav"), nWait)
                        End If
                        Me.NStop = True
                    End If
                End If
            Finally
                enableGameLoop()
            End Try
        End Sub

        Private Sub ChangeSpeechRate(a As SpeechRate)
            Dim flag As Boolean
            If a = SpeechRate.slower Then
                Me.CurrentFreq = (Me.CurrentFreq - &H3E8)
                If (Me.CurrentFreq <= &H5A3C) Then
                    Me.CurrentFreq = &H5A3C
                    flag = False
                    Me.NLS((DXSound.string_0 & "\s_min.wav"), flag)
                ElseIf (Me.CurrentFreq = &HAC44) Then
                    flag = False
                    Me.NLS((DXSound.string_0 & "\s_def.wav"), flag)
                Else
                    flag = False
                    Me.NLS((DXSound.string_0 & "\s_slower.wav"), flag)
                End If
            End If
            If a = SpeechRate.quicker Then
                Me.CurrentFreq = (Me.CurrentFreq + &H3E8)
                If (Me.CurrentFreq >= &H1831C) Then
                    Me.CurrentFreq = &H1831C
                    flag = False
                    Me.NLS((DXSound.string_0 & "\s_max.wav"), flag)
                ElseIf (Me.CurrentFreq = &HAC44) Then
                    flag = False
                    Me.NLS((DXSound.string_0 & "\s_def.wav"), flag)
                Else
                    flag = False
                    Me.NLS((DXSound.string_0 & "\s_quicker.wav"), flag)
                End If
            End If
            Interaction.SaveSetting(Addendums.AppTitle, "Config", "SRate", Conversions.ToString(Me.CurrentFreq))
            Me.NStop = True
        End Sub

        Public Sub CharDied(ByRef Optional dPlayDie As Boolean = False)
            Dim str As String
            Dim flag4 As Boolean
            If (Me.h < 1) Then
                disableGameLoop()
                THConstVars.CannotDoKeydown = True
                Me.MuteSounds()

                If Not dPlayDie Then
                    Dim bCloseFirst As Boolean = True
                    Dim bLoopSound As Boolean = False
                    Dim performEffects As Boolean = False
                    Dim x As Integer = 0
                    Dim y As Integer = 0
                    str = ""
                    flag4 = False
                    DXSound.PlaySound(Me.CharDieSound, bCloseFirst, bLoopSound, performEffects, x, y, str, flag4)
                    Do While (Me.CharDieSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                        Application.DoEvents()
                    Loop
                    If Me.IsFightingLast Then
                        If ((Me.HasKilledBrutus And Me.HasKilledBrutus2) And Me.IsFightingLast) Then
                            Me.BombAlarmSound.Stop()
                            flag4 = True
                            performEffects = False
                            bLoopSound = False
                            y = 0
                            x = 0
                            str = ""
                            bCloseFirst = False
                            DXSound.PlaySound(Me.directSoundSecondaryBuffer8_6, flag4, performEffects, bLoopSound, y, x, str, bCloseFirst)
                            Do While (Me.directSoundSecondaryBuffer8_6.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                                Application.DoEvents()
                            Loop
                        ElseIf Me.IsFightingLast Then
                            flag4 = True
                            performEffects = False
                            bLoopSound = False
                            y = 0
                            x = 0
                            str = ""
                            bCloseFirst = False
                            DXSound.PlaySound(Me.directSoundSecondaryBuffer8_7, flag4, performEffects, bLoopSound, y, x, str, bCloseFirst)
                            Do While (Me.directSoundSecondaryBuffer8_7.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                                Application.DoEvents()
                            Loop
                        End If
                    End If
                    str = "r12.wav"
                    flag4 = True
                    DXSound.Radio(str, flag4)
                    If Me.IsFightingLast Then
                        Me.FinalDuelSound.Stop()
                    End If
                    Me.DuelSound.Stop()
                End If
                If ((Me.HasKilledBrutus And Me.HasKilledBrutus2) And Me.IsFightingLast) Then
                    Me.BombAlarmSound.Stop()
                    Me.TargetSound.Stop()

                    Do While (Me.BigBlastSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                        Application.DoEvents()
                    Loop
                End If
                THConstVars.CannotDoKeydown = False
                flag4 = False
                Me.MainMenu(flag4)
            ElseIf ((Me.h <= 30) And Not Me.WarnedOfHealth) Then
                str = "r16.wav"
                flag4 = False
                DXSound.Radio(str, flag4)
                Me.WarnedOfHealth = True
            ElseIf (Me.h > 30) Then
                Me.WarnedOfHealth = False
            End If
        End Sub

        Private Sub ControlPanelWork(ByRef Optional DoCheats As Boolean = False)
            Dim flag As Boolean
            Dim flag3 As Boolean
            Dim flag4 As Boolean
            Dim flag5 As Boolean
            Dim num2 As Integer
            Dim num3 As Integer
            Dim str3 As String
            Dim flag6 As Boolean
            If Me.HasShutDownCard Then
                THConstVars.CannotDoKeydown = True
                Me.HasShutDownCard = False
                flag3 = True
                flag4 = False
                flag5 = False
                num2 = 0
                num3 = 0
                str3 = ""
                flag6 = False
                DXSound.PlaySound(Me.WorkedPanelSound, flag3, flag4, flag5, num2, num3, str3, flag6)
                machineCountdown = Nothing
                Me.IsWaitingForMachine = True
                Me.IsFightingLast = True
                str3 = "r8.wav"
                flag6 = True
                DXSound.Radio(str3, flag6)
                flag6 = True
                flag5 = False
                flag4 = False
                num3 = 0
                num2 = 0
                str3 = ""
                flag3 = False
                DXSound.PlaySound(Me.TeleportSound, flag6, flag5, flag4, num3, num2, str3, flag3)
                Me.BLastFightBeginSound = DXSound.LoadSound((DXSound.SoundPath & "\beginl2.wav"))
                Me.directSoundSecondaryBuffer8_7 = DXSound.LoadSound((DXSound.SoundPath & "\brutus4.wav"))
                Me.BigBlastSound = DXSound.LoadSound((DXSound.SoundPath & "\bigblast.wav"))
                Do While (Me.TeleportSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                    Application.DoEvents()
                Loop
                Me.px = 10
                Me.py = 110
                flag6 = True
                flag5 = False
                flag4 = False
                num3 = 0
                num2 = 0
                str3 = ""
                flag3 = False
                DXSound.PlaySound(Me.BLastFightBeginSound, flag6, flag5, flag4, num3, num2, str3, flag3)
                Do While (Me.BLastFightBeginSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                    Application.DoEvents()
                Loop
                Me.challs(1).TurnIntoMaster()
                Me.StartMusic()
                str3 = "r6.wav"
                flag6 = True
                DXSound.Radio(str3, flag6)
                THConstVars.CannotDoKeydown = False
                Return
            End If
            If (DoCheats And (Not Me.WorkedPanel Or Not Me.IsFull)) Then
                flag6 = True
                flag5 = False
                flag4 = False
                num3 = 0
                num2 = 0
                str3 = ""
                flag3 = False
                DXSound.PlaySound(Me.AccessDeniedSound, flag6, flag5, flag4, num3, num2, str3, flag3)
                Return
            End If
            If Not Me.WorkedPanel Then
                flag6 = False
                Me.NLS((DXSound.string_0 & "\npanel2.wav"), flag6)
                Dim str2 As String = Interaction.InputBox("You may begin typing into the panel. Press Escape if you wish not to enter any sequences into the panel.", "Control Panel Keypad", "", -1, -1)
                If (str2 = "") Then
                    Me.NNumber.Stop()
                Else
                    flag = True
                    If (Strings.LCase(str2) = Strings.LCase("kill all! die!")) Then
                        Me.WorkedPanel = True
                        flag6 = True
                        flag5 = False
                        flag4 = False
                        num3 = 0
                        num2 = 0
                        str3 = ""
                        flag3 = False
                        DXSound.PlaySound(Me.WorkedPanelSound, flag6, flag5, flag4, num3, num2, str3, flag3)
                        THConstVars.CannotDoKeydown = True
                        str3 = "r3.wav"
                        flag6 = True
                        DXSound.Radio(str3, flag6)
                        THConstVars.CannotDoKeydown = False
                        GoTo Label_02E2
                    End If
                    flag6 = True
                    flag5 = False
                    flag4 = False
                    num3 = 0
                    num2 = 0
                    str3 = ""
                    flag3 = False
                    DXSound.PlaySound(Me.AccessDeniedSound, flag6, flag5, flag4, num3, num2, str3, flag3)
                End If
                Return
            End If
Label_02E2:
            If DoCheats Then
                If (Me.IsFull And Me.WorkedPanel) Then
                    Dim flag2 As Boolean
                    flag6 = False
                    Me.NLS((DXSound.string_0 & "\npanel3.wav"), flag6)
                    Dim str As String = Interaction.InputBox("Cheat:", "Enter Cheat", "", -1, -1)
                    If (str = "") Then
                        Me.NNumber.Stop()
                        Return
                    End If
                    flag = True
                    Select Case Strings.LCase(str)
                        Case "i hate teleports!"
                            Me.DisableTeleports = True
                            flag2 = True
                            Exit Select
                        Case "i want all weapons!"
                            str3 = "laser"
                            num3 = 3
                            Me.SetWeapon(str3, num3)
                            str3 = "gmissile"
                            num3 = 4
                            Me.SetWeapon(str3, num3)
                            str3 = "reflector"
                            num3 = 5
                            Me.SetWeapon(str3, num3)
                            str3 = "control"
                            num3 = 6
                            Me.SetWeapon(str3, num3)
                            flag2 = True
                            Exit Select
                        Case "unlimit my health now!"
                            Me.UnlimitedHealth = True
                            Me.h = ((Me.h + 200))
                            flag2 = True
                            Exit Select
                        Case "unlimit my bullets now!"
                            Me.UnlimitedBullets = True
                            If (Me.Bullets = 0) Then
                                Me.Bullets = 1
                            End If
                            If (Me.bombs = 0) Then
                                Me.bombs = 1
                            End If
                            If (Me.short_2 = 0) Then
                                Me.short_2 = 1
                            End If
                            If (Me.ALaser = 0) Then
                                Me.ALaser = 1
                            End If
                            If (Me.Swrd = 0) Then
                                Me.Swrd = 1
                            End If
                            If (Me.short_3 = 0) Then
                                Me.short_3 = 1
                            End If
                            If (Me.AControl = 0) Then
                                Me.AControl = 1
                            End If
                            flag2 = True
                            Exit Select
                    End Select
                    If Not flag2 Then
                        flag6 = True
                        flag5 = False
                        flag4 = False
                        num3 = 0
                        num2 = 0
                        str3 = ""
                        flag3 = False
                        DXSound.PlaySound(Me.AccessDeniedSound, flag6, flag5, flag4, num3, num2, str3, flag3)
                        Return
                    End If
                    Me.NNumber.Stop()
                    flag6 = True
                    flag5 = False
                    flag4 = False
                    num3 = 0
                    num2 = 0
                    str3 = ""
                    flag3 = False
                    DXSound.PlaySound(Me.WorkedPanelSound, flag6, flag5, flag4, num3, num2, str3, flag3)
                Else
                    flag6 = True
                    flag5 = False
                    flag4 = False
                    num3 = 0
                    num2 = 0
                    str3 = ""
                    flag3 = False
                    DXSound.PlaySound(Me.AccessDeniedSound, flag6, flag5, flag4, num3, num2, str3, flag3)
                    Return
                End If
            End If
            If (flag AndAlso ((1.0! + Conversion.Int(CSng((2.0! * VBMath.Rnd)))) = 2.0!)) Then
                Me.TeleportsAreClosed = True
                flag6 = True
                flag5 = False
                flag4 = False
                num3 = 0
                num2 = 0
                str3 = ""
                flag3 = False
                DXSound.PlaySound(Me.AlarmSound, flag6, flag5, flag4, num3, num2, str3, flag3)
                Me.DetectRange = 3
                RecruitGuards(15)
            End If
        End Sub

        Private Sub CountdownMachine(timestamp As Long)
            If Not Me.IsWaitingForMachine OrElse Not machineCountdown.SecondIsDue(timestamp) Then Return
            Dim flag As Boolean
            Dim flag2 As Boolean
            Dim flag3 As Boolean
            Dim num As Integer
            Dim num2 As Integer
            Dim str As String
            Dim flag4 As Boolean
            If (Me.CMachine <= 0) Then
                Me.IsWaitingForMachine = False
                Me.HasTurnedOffMachine = True
                flag = True
                flag2 = False
                flag3 = False
                num = 0
                num2 = 0
                str = ""
                flag4 = False
                DXSound.PlaySound(Me.MachineTurnOffSound, flag, flag2, flag3, num, num2, str, flag4)
                Me.MachineSound.Stop()
                str = "r9.wav"
                flag4 = False
                DXSound.Radio(str, flag4)
            Else
                Me.CMachine = ((Me.CMachine - 1))
                flag4 = True
                flag3 = False
                flag2 = False
                num2 = 0
                num = 0
                str = ""
                flag = False
                DXSound.PlaySound(Me.BombBeepSound, flag4, flag3, flag2, num2, num, str, flag)
            End If
        End Sub

        Private Sub DepthDecrease()
            If (Me.WDepth > 0) Then
                Me.WDepth = ((Me.WDepth - 1))
            End If
            If (Not IsResting And Me.WDepth = 0) Then
                Dim bCloseFirst As Boolean = True
                Dim bLoopSound As Boolean = False
                Dim performEffects As Boolean = False
                Dim x As Integer = 0
                Dim y As Integer = 0
                Dim dVolume As String = ""
                Dim waitTillDone As Boolean = False
                DXSound.PlaySound(Me.BreathSound, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
                Me.WaterSound.Stop()
                Me.IsResting = True
                Me.DidNotSwim = 0
            End If
        End Sub

        Private Sub DepthIncrease()
            Me.IsResting = False
            If (Me.WDepth < maxDepth) Then
                Me.WDepth = ((Me.WDepth + 1))
            End If
            If (Me.WDepth = 1) Then
                Me.BreathSound.Stop()
                Dim z As Integer = 0
                DXSound.smethod_1(Me.JumpInWaterSound, True, False, Me.px, Me.py, z)
                Dim bCloseFirst As Boolean = True
                Dim bLoopSound As Boolean = True
                Dim performEffects As Boolean = False
                z = 0
                Dim y As Integer = 0
                Dim dVolume As String = ""
                Dim waitTillDone As Boolean = False
                DXSound.PlaySound(Me.WaterSound, bCloseFirst, bLoopSound, performEffects, z, y, dVolume, waitTillDone)
                Me.IsResting = False
            End If
        End Sub

        Private Sub Determine()
            Dim destinationVerified As Boolean
            While DetermineTile(destinationVerified)
                ' A teleport arrival is processed just like the original square.
            End While
        End Sub

        Private Function DetermineTile(ByRef destinationVerified As Boolean) As Boolean
            Dim flag As Boolean
            Dim flag2 As Boolean
            Dim flag3 As Boolean
            Dim num As Integer
            Dim num2 As Integer
            Dim str As String
            Dim flag4 As Boolean
            Dim waterTerrain As Boolean = Me.BGrid(Me.px, Me.py) = Me.Water
            If Not waterTerrain AndAlso Me.IsInWater Then
                Me.IsInWater = False
                waterLastTimestamp = Nothing
                Me.SubPX = 0
                Me.SubPY = 0
                flag = True
                flag2 = False
                flag3 = False
                num = 0
                num2 = 0
                str = ""
                flag4 = False
                DXSound.PlaySound(Me.BreathSound, flag, flag2, flag3, num, num2, str, flag4)
                Me.WaterSound.Stop()
                Me.WDepth = 0
                Me.DidNotSwim = 0
                Me.IsResting = False
                Me.h = Me.WH
                Me.JustCameFromWater = True
            End If
            Dim num4 As Integer = (Math.Round(Conversion.Val(Conversions.ToString(CInt(Me.Grid(Me.px, Me.py))))))
            If (num4 = Me.Treasure) Then
                If Me.HasKilledBrutus Then
                    THConstVars.CannotDoKeydown = True
                    flag4 = True
                    flag3 = False
                    flag2 = False
                    num2 = 0
                    num = 0
                    str = ""
                    flag = False
                    DXSound.PlaySound(Me.VaultUpSound, flag4, flag3, flag2, num2, num, str, flag)
                    Do While (Me.VaultUpSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                        Application.DoEvents()
                    Loop
                    flag4 = True
                    flag3 = False
                    flag2 = False
                    num2 = 0
                    num = 0
                    str = ""
                    flag = False
                    DXSound.PlaySound(Me.GetSound, flag4, flag3, flag2, num2, num, str, flag)
                    Me.HasShutDownCard = True
                    THConstVars.CannotDoKeydown = False
                    Return False
                End If
                If (Me.HasKey And Me.WorkedPanel) Then
                    If Not Me.IsFightingLast Then
                        THConstVars.CannotDoKeydown = True
                        Me.IsFightingLast = True
                        flag4 = True
                        flag3 = False
                        flag2 = False
                        num2 = 0
                        num = 0
                        str = ""
                        flag = False
                        DXSound.PlaySound(Me.TeleportSound, flag4, flag3, flag2, num2, num, str, flag)
                        Me.LastFightBeginSound = DXSound.LoadSound((DXSound.SoundPath & "\beginl.wav"))
                        Me.TalkToBrutusSound = DXSound.LoadSound((DXSound.SoundPath & "\talk2brutus.wav"))
                        Me.KillBrutusSound = DXSound.LoadSound((DXSound.SoundPath & "\brutusdietalk.wav"))
                        Me.directSoundSecondaryBuffer8_7 = DXSound.LoadSound((DXSound.SoundPath & "\brutus4.wav"))
                        Do While (Me.TeleportSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                            Application.DoEvents()
                        Loop
                        Me.px = 10
                        Me.py = 110
                        flag4 = True
                        flag3 = False
                        flag2 = False
                        num2 = 0
                        num = 0
                        str = ""
                        flag = False
                        DXSound.PlaySound(Me.LastFightBeginSound, flag4, flag3, flag2, num2, num, str, flag)
                        Do While (Me.LastFightBeginSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                            Application.DoEvents()
                        Loop
                        flag4 = True
                        flag3 = False
                        flag2 = False
                        num2 = 0
                        num = 0
                        str = ""
                        flag = False
                        DXSound.PlaySound(Me.TalkToBrutusSound, flag4, flag3, flag2, num2, num, str, flag)
                        Do While (Me.TalkToBrutusSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                            Application.DoEvents()
                        Loop
                        Me.challs(1).TurnIntoMaster()
                        Me.StartMusic()
                        str = "r7.wav"
                        flag4 = True
                        DXSound.Radio(str, flag4)
                        flag4 = False
                        Me.DoIfDemo(flag4)
                        THConstVars.CannotDoKeydown = False
                    Else
                        flag4 = True
                        flag3 = False
                        flag2 = False
                        num2 = 0
                        num = 0
                        str = ""
                        flag = False
                        DXSound.PlaySound(Me.AccessDeniedSound, flag4, flag3, flag2, num2, num, str, flag)
                    End If
                Else
                    If (Not Me.WorkedPanel And Me.HasKey) Then
                        flag4 = True
                        flag3 = False
                        flag2 = False
                        num2 = 0
                        num = 0
                        str = ""
                        flag = False
                        DXSound.PlaySound(Me.AccessDeniedSound, flag4, flag3, flag2, num2, num, str, flag)
                        Return False
                    End If
                    flag4 = True
                    flag3 = False
                    flag2 = False
                    num2 = 0
                    num = 0
                    str = ""
                    flag = False
                    DXSound.PlaySound(Me.TurnKnobSound, flag4, flag3, flag2, num2, num, str, flag)
                End If
            Else
                Select Case num4
                    Case 1
                        Me.snake()
                        Return False
                    Case 2
                        Me.Sword()
                        Return False
                    Case 3
                        Me.Bullets = ((Me.Bullets + 10))
                        Me.Grid(Me.px, Me.py) = 0
                        Return False
                    Case 4
                        Me.h = ((Me.h + 5))
                        Me.AllThingReplace(Me.px, Me.py, 0)
                        flag4 = True
                        flag3 = False
                        flag2 = False
                        num2 = 0
                        num = 0
                        str = ""
                        flag = False
                        DXSound.PlaySound(Me.PickUpHealthSound, flag4, flag3, flag2, num2, num, str, flag)
                        Return False
                    Case 5
                        If Me.DisableTeleports Then Return False
                        If Me.TeleportsAreClosed Then
                            If Me.NumAlert <> 0 Then
                                DXSound.PlaySound(Me.AccessDeniedSound, True, False)
                                Return False
                            End If
                            Me.TeleportsAreClosed = False
                            Return True
                        End If

                        ' Gameplay and save installation keep the map stable during this
                        ' chain. Check once, before any sound, random draw or relocation.
                        If Not destinationVerified Then
                            If Not HasTeleportExit() Then
                                DXSound.PlaySound(Me.AccessDeniedSound, True, False)
                                Return False
                            End If
                            destinationVerified = True
                        End If

                        THConstVars.CannotDoKeydown = True
                        DXSound.PlaySound(Me.TeleportSound, True, False)
                        Do While Me.TeleportSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING
                            Application.DoEvents()
                        Loop
                        Do
                            Me.px = CInt(Math.Round(CDbl(1.0! + Conversion.Int(CSng(Me.x * VBMath.Rnd())))))
                            Me.py = CInt(Math.Round(CDbl(1.0! + Conversion.Int(CSng(Me.y * VBMath.Rnd())))))
                        Loop Until CanTeleportTo(Me.px, Me.py)
                        THConstVars.CannotDoKeydown = False
                        Return True
                End Select
                If (num4 = Me.Key) Then
                    If Me.WorkedPanel Then
                        Me.HasKey = True
                        Me.Grid(Me.px, Me.py) = 0
                        flag4 = True
                        flag3 = False
                        flag2 = False
                        num2 = 0
                        num = 0
                        str = ""
                        flag = False
                        DXSound.PlaySound(Me.GetSound, flag4, flag3, flag2, num2, num, str, flag)
                        str = "r5.wav"
                        flag4 = False
                        DXSound.Radio(str, flag4)
                    Else
                        flag4 = True
                        flag3 = False
                        flag2 = False
                        num2 = 0
                        num = 0
                        str = ""
                        flag = False
                        DXSound.PlaySound(Me.DisChestSound, flag4, flag3, flag2, num2, num, str, flag)
                        RecruitGuards(15, yieldAfterCandidate:=True)
                    End If
                ElseIf (num4 = Me.ControlPanel) Then
                    flag4 = False
                    Me.ControlPanelWork(flag4)
                ElseIf (num4 = Me.RBomb) Then
                    num2 = 10
                    num = 0
                    Me.ReflectHit(num2, num)
                    Me.Grid(Me.px, Me.py) = Me.BGrid(Me.px, Me.py)
                ElseIf num4 = Me.Water OrElse (Not Me.IsFightingLast AndAlso waterTerrain AndAlso
                        (IsOpponentMarker(num4) OrElse IsMissileOverlayOnWater(Me.px, Me.py))) Then
                    If Not Me.IsFightingLast Then
                        If Not Me.IsInWater Then
                            Me.IsInWater = True
                            waterLastTimestamp = Nothing
                            Me.BreathSound.Stop()
                            num2 = 0
                            DXSound.smethod_1(Me.JumpInWaterSound, True, False, Me.px, Me.py, num2)
                            flag4 = True
                            flag3 = True
                            flag2 = False
                            num2 = 0
                            num = 0
                            str = ""
                            flag = False
                            DXSound.PlaySound(Me.WaterSound, flag4, flag3, flag2, num2, num, str, flag)
                            Me.IsResting = False
                            Me.WH = Me.h
                            Me.WDepth = 1
                        End If
                    Else
                        Me.px = Me.TX
                        Me.py = Me.TY
                        flag4 = True
                        flag3 = False
                        flag2 = False
                        num2 = 0
                        num = 0
                        str = ""
                        flag = False
                        DXSound.PlaySound(Me.AccessDeniedSound, flag4, flag3, flag2, num2, num, str, flag)
                    End If
                ElseIf (num4 = Me.Laser) Then
                    str = "laser"
                    num2 = 0
                    Me.SetWeapon(str, num2)
                    flag4 = True
                    flag3 = False
                    flag2 = False
                    num2 = 0
                    num = 0
                    str = ""
                    flag = False
                    DXSound.PlaySound(Me.PickUpSWeaponSound, flag4, flag3, flag2, num2, num, str, flag)
                    Me.ALaser = 200
                    num2 = 0
                    Me.AllThingReplace(Me.px, Me.py, num2)
                ElseIf (num4 = Me.Missile) Then
                    str = "gmissile"
                    num2 = 0
                    Me.SetWeapon(str, num2)
                    flag4 = True
                    flag3 = False
                    flag2 = False
                    num2 = 0
                    num = 0
                    str = ""
                    flag = False
                    DXSound.PlaySound(Me.PickUpSWeaponSound, flag4, flag3, flag2, num2, num, str, flag)
                    Me.short_2 = 3
                    num2 = 0
                    Me.AllThingReplace(Me.px, Me.py, num2)
                ElseIf (num4 = Me.Reflector) Then
                    str = "reflector"
                    num2 = 0
                    Me.SetWeapon(str, num2)
                    flag4 = True
                    flag3 = False
                    flag2 = False
                    num2 = 0
                    num = 0
                    str = ""
                    flag = False
                    DXSound.PlaySound(Me.PickUpSWeaponSound, flag4, flag3, flag2, num2, num, str, flag)
                    Me.short_3 = 5
                    num2 = 0
                    Me.AllThingReplace(Me.px, Me.py, num2)
                ElseIf (num4 = Me.controler) Then
                    str = "control"
                    num2 = 0
                    Me.SetWeapon(str, num2)
                    flag4 = True
                    flag3 = False
                    flag2 = False
                    num2 = 0
                    num = 0
                    str = ""
                    flag = False
                    DXSound.PlaySound(Me.PickUpSWeaponSound, flag4, flag3, flag2, num2, num, str, flag)
                    Me.AControl = 100
                    num2 = 0
                    Me.AllThingReplace(Me.px, Me.py, num2)
                ElseIf (num4 = Me.Mine) Then
                    If Not Me.UnlimitedHealth Then
                        Me.h = 0
                    Else
                        num2 = 0
                        Me.AllThingReplace(Me.px, Me.py, num2)
                    End If
                    num2 = 0
                    DXSound.smethod_1(Me.GExplodeSound, True, False, Me.px, Me.py, num2)
                End If
            End If
            If Not Me.IsChall(Me.px, Me.py) AndAlso Not IsMissileOverlayOnWater(Me.px, Me.py) Then
                Me.BGrid(Me.px, Me.py) = Me.Grid(Me.px, Me.py)
            End If
            Return False
        End Function

        Private Function IsMissileOverlayOnWater(column As Integer, row As Integer) As Boolean
            Return Me.HasActiveGuidedMissile AndAlso Me.GX = column AndAlso Me.GY = row AndAlso
                Me.Grid(column, row) = Me.short_1 AndAlso Me.BGrid(column, row) = Me.Water
        End Function

        Private Function CanTeleportTo(column As Integer, row As Integer) As Boolean
            If column <= 1 OrElse column >= Me.x - 1 OrElse row <= 1 OrElse
                row >= Me.y - 1 OrElse row <= Conversion.Int(Me.y / 10) Then Return False

            Dim tile As Integer = Me.Grid(column, row)
            Return tile <> Me.Wall AndAlso tile <> Me.Water AndAlso tile <> Me.Mine AndAlso tile <> Me.MineGuard
        End Function

        Private Function HasTeleportExit() As Boolean
            For column As Integer = 2 To Me.x - 2
                For row As Integer = 2 To Me.y - 2
                    If CanTeleportTo(column, row) AndAlso Me.Grid(column, row) <> 5 Then Return True
                Next
            Next
            Return False
        End Function

        Private Sub DisableInDemo()
            THF.F.Text = (Me.DefCaption & ": Demonstration Version")
        End Sub

        Protected Overrides Sub Dispose(ByVal Disposing As Boolean)
            If (Disposing AndAlso (Not Me.components Is Nothing)) Then
                Me.components.Dispose()
            End If
            MyBase.Dispose(Disposing)
        End Sub

        Public Sub DoIfDemo(ByRef Optional tdisplay As Boolean = False)
            If (Not Me.IsFull AndAlso Not tdisplay) Then
                Me.NNumber.Stop()
                Me.NStop = False
                Addendums.WriteToClipboard("http://www.bpcprograms.com")
                Dim nWait As Boolean = True
                Me.NLS((DXSound.string_0 & "\ndemo.wav"), nWait)
                Interaction.MsgBox(("Thank you for trying the demo version of " & Addendums.AppTitle & ". You can find out more about this game or purchase it at our website: http://www.bpcprograms.com."), MsgBoxStyle.Information, "Demo")
                Me.ShutDown()
            End If
        End Sub

        Private Sub DoIfEscapingFromBomb(timestamp As Long)
            If Not Me.IsEscapingFromBomb OrElse Not escapeCountdown.SecondIsDue(timestamp) Then Return
            If Me.EBomb > 0 Then Me.EBomb -= 1
            Dim bCloseFirst As Boolean = True
            Dim bLoopSound As Boolean = False
            Dim performEffects As Boolean = False
            Dim x As Integer = 0
            Dim y As Integer = 0
            Dim dVolume As String = ""
            Dim waitTillDone As Boolean = False
            DXSound.PlaySound(Me.BombBeepSound, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
            If (Me.EBomb <= 60) Then
                waitTillDone = False
                performEffects = True
                bLoopSound = False
                y = 0
                x = 0
                dVolume = ""
                bCloseFirst = False
                DXSound.PlaySound(Me.BombAlarmSound, waitTillDone, performEffects, bLoopSound, y, x, dVolume, bCloseFirst)
            End If
            If (Me.EBomb <= 0) Then
                Me.IsEscapingFromBomb = False
                waitTillDone = True
                performEffects = False
                bLoopSound = False
                y = 0
                x = 0
                dVolume = ""
                bCloseFirst = False
                DXSound.PlaySound(Me.BigBlastSound, waitTillDone, performEffects, bLoopSound, y, x, dVolume, bCloseFirst)
                Me.MuteSounds()
                Me.h = 0
            End If
        End Sub

        Private Sub ResetWaterTiming()
            waterElapsedTicks = 0
            waterLastTimestamp = Nothing
        End Sub

        Private Sub DoIfInWater(timestamp As Long)
            If Not IsInWater Then
                waterLastTimestamp = Nothing
                Return
            End If

            If waterLastTimestamp.HasValue Then
                Dim elapsed As Long = timestamp - waterLastTimestamp.Value
                If elapsed >= 0 AndAlso elapsed <= Stopwatch.Frequency * WaterStallMilliseconds \ 1000 Then
                    waterElapsedTicks += elapsed
                End If
            End If
            waterLastTimestamp = timestamp
            Dim checkpoint As Long = Stopwatch.Frequency * WaterCheckpointMilliseconds \ 1000
            If waterElapsedTicks < checkpoint Then Return
            ' Preserve ordinary jitter without replaying missed checkpoints.
            waterElapsedTicks -= checkpoint
            If Not Me.IsResting Then
                Me.DidNotSwim = ((Me.DidNotSwim + 1))
                If (Me.DidNotSwim >= 2) Then
                    Me.DepthIncrease()
                End If
                If (Me.WDepth < 10) Then
                    Me.SubHealth(10)
                Else
                    Me.SubHealth(20)
                End If
            ElseIf (Me.h < Me.WH) Then ' If resting
                Me.h = ((Me.h + 3))
            End If
        End Sub

        Private Sub EMove_Tick()
            If Not HasDoneInit Then
                Exit Sub
            End If
            If IsInPauseState Or THConstVars.CannotDoKeydown Then
                Exit Sub
            End If
            For i As Integer = 1 To Me.ChallAmount
                Me.challs(i).Activate()
            Next i
        End Sub

        Private Sub EnableInFull()
            Me.IsFull = True
            THF.F.Text = (Me.DefCaption & ": Registered to Open-Source")
        End Sub

        Private Sub ResetMindControlTiming()
            mindControlLastTimestamp = Nothing
            mindControlCheckpointProgress = 0
        End Sub

        Private Sub EndControl(timestamp As Long)
            If Not Me.IsControling Then Return

            If mindControlLastTimestamp.HasValue Then
                Dim elapsed As Long = timestamp - mindControlLastTimestamp.Value
                If elapsed >= 0 AndAlso elapsed <= Stopwatch.Frequency * MindControlStallMilliseconds \ 1000 Then
                    ' Scale by the checkpoint count so the fractional intervals sum to exactly the duration.
                    mindControlCheckpointProgress += elapsed * MindControlCheckpointCount
                End If
            End If
            mindControlLastTimestamp = timestamp
            Dim checkpointThreshold As Long = Stopwatch.Frequency * MindControlDurationSeconds
            If mindControlCheckpointProgress < checkpointThreshold Then Return
            mindControlCheckpointProgress -= checkpointThreshold

            Dim released As chall = Me.challs(CInt(Me.WControl))
            If Me.SControl >= MindControlCheckpointCount - 1 OrElse released.A <= 0 Then
                Me.IsControling = False
                Me.SControl = 0
                released.IsBeingControled = False
                If Not released.IsMaster Then
                    released.A = 0
                Else
                    released.A -= 5
                End If
                If Not released.IsLivingOpponent Then RestoreOpponentTile(released)
                RefreshOpponent(released)
                Me.WControl = 0
                ResetMindControlTiming()
            Else
                Me.SControl += 1
            End If
        End Sub

        Private Sub EndReflector(timestamp As Long)
            If Not Me.DoingReflector Then Return

            If reflectorLastTimestamp.HasValue Then
                Dim elapsed As Long = timestamp - reflectorLastTimestamp.Value
                If elapsed >= 0 AndAlso elapsed <= Stopwatch.Frequency * ReflectorStallMilliseconds \ 1000 Then
                    reflectorElapsedTicks += elapsed
                End If
            End If
            reflectorLastTimestamp = timestamp
            If reflectorElapsedTicks < Stopwatch.Frequency * ReflectorDurationSeconds Then Return

            Me.DoingReflector = False
            Me.ReflectorSound.Stop()
        End Sub

        Private Sub ResetReflectorTiming()
            reflectorElapsedTicks = 0
            reflectorLastTimestamp = Nothing
        End Sub

        Private Sub ExitGame()
            Me.NStop = True
            Me.NNumber.Stop()
            Dim nWait As Boolean = False
            Me.NLS((DXSound.string_0 & "\exiting1.wav"), nWait)
            Dim num As Integer = (Interaction.MsgBox("Are you sure you want to exit Treasure Hunt?", (MsgBoxStyle.Question Or MsgBoxStyle.YesNo), "Question"))
            If (num = 6) Then
                Me.ShutDown()
            End If
        End Sub

        Private Function file_load_click() As Boolean
            Dim wasRunning As Boolean = Timer1.Enabled
            disableGameLoop()
            Try
                If Not Me.IsFull OrElse Me.IsFightingLast Then
                    DXSound.PlaySound(Me.AccessDeniedSound, True, False)
                    Return False
                End If

                Dim slot As String = PromptForLoadSlot()
                If slot = "" Then Return False

                Dim saved As SavedGame
                Try
                    Dim slotNumber As Double = Conversion.Val(slot)
                    ' Preserve legacy slot spellings such as " 2", within the save directory.
                    If slot.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 OrElse
                        slotNumber <= 0 OrElse slotNumber >= 4 Then
                        Throw New InvalidDataException("Enter a save slot from 1 to 3.")
                    End If

                    Dim savePath As String = Path.Combine(Addendums.FilePath, "thsave" & slot & ".ths")
                    saved = ReadSavedGame(savePath)
                    PrepareSavedGame(saved)
                Catch ex As FileNotFoundException
                    ShowLoadFailure("There is no saved game in that slot.")
                    Return False
                Catch ex As InvalidDataException
                    ShowLoadFailure(ex.Message)
                    Return False
                Catch ex As IOException
                    ShowLoadFailure("The save file could not be read.")
                    Return False
                Catch ex As UnauthorizedAccessException
                    ShowLoadFailure("Access to the save file was denied.")
                    Return False
                Catch ex As System.Security.SecurityException
                    ShowLoadFailure("Access to the save file was denied.")
                    Return False
                Catch ex As COMException
                    ShowLoadFailure("The saved game's audio could not be prepared.")
                    Return False
                Catch ex As ArgumentException
                    ShowLoadFailure("Enter a save slot from 1 to 3.")
                    Return False
                Catch ex As OverflowException
                    ShowLoadFailure("The save contains a number outside the supported range.")
                    Return False
                End Try

                InstallSavedGame(saved)
                Me.NNumber.Stop()
                DXSound.PlaySound(Me.ClickSound, True, True)
                THConstVars.CannotDoKeydown = True
                DXSound.PlaySound(Me.directSoundSecondaryBuffer8_0, True, False)
                Do While Me.directSoundSecondaryBuffer8_0.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING
                Loop
                If Me.HasKilledBrutus Then Me.DoIfDemo(False)
                Me.StopTimer()
                Me.ClickSound.Stop()
                DXSound.PlaySound(Me.NLoadSuccessfulSound, True, False)
                Do While Me.NLoadSuccessfulSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING
                    Application.DoEvents()
                Loop
                Me.StartMusic()
                Me.UnmuteSounds()
                THConstVars.CannotDoKeydown = False
                Me.Determine()
                Return True
            Finally
                Timer1.Enabled = wasRunning
            End Try
        End Function

        Private Function PromptForLoadSlot() As String
            Using buffers As New DXSound.LoadSoundBuffers
                Dim cue As DirectSoundSecondaryBuffer8 = Nothing
                Try
                    cue = buffers.Create(DXSound.string_0 & "\nloadgame1.wav", CONST_DSBCAPSFLAGS.DSBCAPS_CTRLFREQUENCY)
                    cue.SetFrequency(Me.CurrentFreq)
                    DXSound.PlaySound(cue, True, False)
                Catch ex As COMException
                    Debug.WriteLine(ex)
                End Try

                Try
                    Return InputBox("Slot (1-3):", "Load Game", "", -1, -1)
                Finally
                    If cue IsNot Nothing Then
                        Try
                            cue.Stop()
                        Catch ex As COMException
                            Debug.WriteLine(ex)
                        End Try
                    End If
                End Try
            End Using
        End Function

        Private Sub ShowLoadFailure(message As String)
            MessageBox.Show(Me, message, "Load Game", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Sub

        Private Function ReadSavedGame(savePath As String) As SavedGame
            ' Preserve the padding cells, which are outside the serialized map.
            Dim saved As New SavedGame With {
                .Visited = DirectCast(Me.CGrid.Clone(), Single(,)),
                .Terrain = DirectCast(Me.BGrid.Clone(), Integer(,)),
                .VisibleGrid = DirectCast(Me.Grid.Clone(), Integer(,))
            }
            Using input As New StreamReader(savePath, Encoding.Default)
                Dim reader As New LegacySaveReader(input)
                saved.IsFirstTimeLoading = reader.ReadBoolean()

                ' The visit map precedes the dimension fields in the legacy format.
                For column As Integer = 1 To MapWidth
                    For row As Integer = 1 To MapHeight
                        saved.Visited(column, row) = reader.ReadSingle()
                    Next
                Next

                saved.IsControling = reader.ReadBoolean()
                saved.SControl = reader.ReadInteger()
                saved.WControl = reader.ReadLong()
                saved.AControl = reader.ReadInteger()
                saved.UnlimitedHealth = reader.ReadBoolean()
                saved.UnlimitedBullets = reader.ReadBoolean()
                saved.h = reader.ReadInteger()
                saved.x = reader.ReadInteger()
                saved.y = reader.ReadInteger()
                If saved.x <> MapWidth OrElse saved.y <> MapHeight Then
                    Throw New InvalidDataException("The map dimensions do not match this version of Treasure Hunt.")
                End If
                saved.Swrd = reader.ReadInteger()
                saved.Bullets = reader.ReadInteger()
                saved.Accuracy = reader.ReadInteger()
                saved.WinX = reader.ReadInteger()
                saved.WinY = reader.ReadInteger()
                saved.px = reader.ReadInteger()
                saved.py = reader.ReadInteger()
                saved.ch = reader.ReadInteger()
                saved.HasKey = reader.ReadBoolean()
                saved.WorkedPanel = reader.ReadBoolean()
                saved.Points = reader.ReadInteger()
                saved.bombs = reader.ReadInteger()
                saved.KeyX = reader.ReadInteger()
                saved.KeyY = reader.ReadInteger()
                saved.PanelX = reader.ReadInteger()
                saved.PanelY = reader.ReadInteger()
                saved.IsFightingLast = reader.ReadBoolean()
                saved.HasKilledBrutus = reader.ReadBoolean()
                saved.WH = reader.ReadInteger()
                saved.MineX = reader.ReadInteger()
                saved.MineY = reader.ReadInteger()
                saved.BlewUpMineControl = reader.ReadBoolean()
                saved.ALaser = reader.ReadInteger()
                saved.short_2 = reader.ReadInteger()
                saved.short_3 = reader.ReadInteger()
                saved.IsDoingGMissile = reader.ReadBoolean()
                saved.GSpeed = reader.ReadInteger()
                saved.GFront = reader.ReadInteger()
                saved.IsInWater = reader.ReadBoolean()
                saved.WDepth = reader.ReadInteger()
                saved.SubPX = reader.ReadInteger()
                saved.SubPY = reader.ReadInteger()
                saved.DoingReflector = reader.ReadBoolean()
                saved.GX = reader.ReadInteger()
                saved.GY = reader.ReadInteger()
                saved.RCount = reader.ReadInteger()
                saved.IsWaitingForMachine = reader.ReadBoolean()
                saved.CMachine = reader.ReadInteger()
                saved.HasShutDownCard = reader.ReadBoolean()
                saved.DisableTeleports = reader.ReadBoolean()
                saved.NumAlert = reader.ReadInteger()
                saved.ChallNum = reader.ReadInteger()
                saved.ChallAmount = reader.ReadInteger()
                saved.WPos = reader.ReadInteger()
                saved.HasTurnedOffMachine = reader.ReadBoolean()
                saved.HasBlownUpMachine = reader.ReadBoolean()
                saved.MachineX = reader.ReadInteger()
                saved.MachineY = reader.ReadInteger()
                saved.ExitX = reader.ReadInteger()
                saved.ExitY = reader.ReadInteger()
                saved.EBomb = reader.ReadInteger()
                saved.IsEscapingFromBomb = reader.ReadBoolean()
                saved.HasMainKey = reader.ReadBoolean()
                saved.HasKilledMouse = reader.ReadBoolean()
                saved.HasKilledBrutus2 = reader.ReadBoolean()
                saved.SGen = reader.ReadInteger()
                saved.Difficulty = reader.ReadSingle()

                ValidateSavedGame(saved)
                For index As Integer = 0 To saved.Weapons.Length - 1
                    Dim weapon As String = reader.ReadWeapon()
                    If weapon <> "" AndAlso Not Me.fireRates.ContainsKey(Strings.LCase(weapon)) Then
                        Throw New InvalidDataException("The save contains an unknown weapon.")
                    End If
                    saved.Weapons(index) = weapon
                Next
                If saved.Weapons(saved.WPos) = "" Then
                    Throw New InvalidDataException("The save selects an empty weapon slot.")
                End If

                ReDim saved.Guards(saved.ChallAmount)
                For index As Integer = 1 To saved.ChallAmount
                    Dim health As Integer = reader.ReadInteger()
                    Dim fighting As Boolean = reader.ReadBoolean()
                    Dim guardX As Integer = reader.ReadInteger()
                    Dim guardY As Integer = reader.ReadInteger()
                    Dim moveDelay As Integer = reader.ReadInteger()
                    Dim hitDelay As Integer = reader.ReadInteger()
                    Dim dead As Boolean = reader.ReadBoolean()
                    Dim master As Boolean = reader.ReadBoolean()
                    Dim hasKey As Boolean = reader.ReadBoolean()
                    Dim hasFoundOnce As Boolean = reader.ReadBoolean()
                    Dim controlled As Boolean = reader.ReadBoolean()
                    Dim poisoned As Boolean = reader.ReadBoolean()
                    ' A finalized dead guard can remain in the legacy map's (0, 0) padding.
                    Dim inactiveAtOrigin As Boolean = guardX = 0 AndAlso guardY = 0 AndAlso
                        dead AndAlso health <= 0 AndAlso Not fighting AndAlso Not master AndAlso
                        Not controlled AndAlso saved.WControl <> index
                    If (Not IsMapPosition(guardX, guardY) AndAlso Not inactiveAtOrigin) OrElse
                        moveDelay < 0 OrElse hitDelay < 0 Then
                        Throw New InvalidDataException("The save contains an invalid guard position or delay.")
                    End If

                    ' Every mission phase promotes the first guard to the final opponent.
                    If master AndAlso index <> 1 Then
                        Throw New InvalidDataException("The save contains an invalid mission opponent.")
                    End If
                    Dim guard As New chall
                    guard.InitializeState(guardX, guardY, index, health, moveDelay, hitDelay, dead)
                    guard.IsFighting = fighting
                    guard.IsMaster = master
                    guard.HasKey = hasKey
                    guard.HasFoundOnce = hasFoundOnce
                    guard.IsBeingControled = controlled
                    guard.IsPoisoned = poisoned
                    ' Keep the original loader's Boolean conversion of the saved needle count.
                    Dim needleFlag As Boolean = reader.ReadNeedleFlag()
                    guard.NumOfNeedles = -(needleFlag > False)
                    saved.Guards(index) = guard
                Next

                For column As Integer = 1 To MapWidth
                    For row As Integer = 1 To MapHeight
                        Dim tile As Integer = reader.ReadInteger()
                        If tile < 0 OrElse tile >= Me.stuff.Length Then
                            Throw New InvalidDataException("The save contains an unknown map tile.")
                        End If
                        saved.Terrain(column, row) = tile
                        saved.VisibleGrid(column, row) = tile
                    Next
                Next
                reader.RequireEndOfFile()
            End Using
            Return saved
        End Function

        Private Sub ValidateSavedGame(saved As SavedGame)
            If Not IsMapPosition(saved.px, saved.py) OrElse Not IsMapPosition(saved.WinX, saved.WinY) OrElse
                Not IsMapPosition(saved.KeyX, saved.KeyY) OrElse Not IsMapPosition(saved.PanelX, saved.PanelY) OrElse
                Not IsMapPosition(saved.MineX, saved.MineY) OrElse Not IsMapPosition(saved.MachineX, saved.MachineY) OrElse
                Not IsMapPosition(saved.ExitX, saved.ExitY) Then
                Throw New InvalidDataException("The save contains coordinates outside the map.")
            End If
            If saved.WPos < 0 OrElse saved.WPos >= saved.Weapons.Length Then
                Throw New InvalidDataException("The save contains an invalid weapon index.")
            End If
            If saved.ChallAmount < 1 OrElse saved.ChallAmount > DefaultGuardCount OrElse
                saved.ChallNum < 1 OrElse saved.ChallNum > saved.ChallAmount OrElse
                saved.WControl < 0 OrElse saved.WControl > saved.ChallAmount OrElse
                (saved.IsControling AndAlso saved.WControl = 0) Then
                Throw New InvalidDataException("The save contains an invalid guard count or index.")
            End If
            If saved.Difficulty < THConstVars.Easy OrElse saved.Difficulty > THConstVars.Impossible OrElse
                saved.Difficulty <> Math.Truncate(saved.Difficulty) Then
                Throw New InvalidDataException("The save contains an invalid difficulty.")
            End If
            If saved.IsEscapingFromBomb AndAlso Not saved.HasTurnedOffMachine Then
                Throw New InvalidDataException("The save contains an invalid machine escape state.")
            End If
            ' An inactive missile can be at its default coordinates or one step outside the map.
            If saved.GX < 0 OrElse saved.GX > MapWidth + 1 OrElse saved.GY < 0 OrElse saved.GY > MapHeight + 1 OrElse
                (saved.IsDoingGMissile AndAlso Not IsMapPosition(saved.GX, saved.GY)) OrElse
                saved.GSpeed < 0 OrElse saved.GSpeed > 10 OrElse
                (saved.GFront <> 0 AndAlso saved.GFront <> 90 AndAlso saved.GFront <> 180 AndAlso saved.GFront <> 270) OrElse
                saved.WDepth < 0 OrElse saved.WDepth > Me.maxDepth Then
                Throw New InvalidDataException("The save contains an invalid missile or swimming state.")
            End If
        End Sub

        Private Shared Function IsMapPosition(column As Integer, row As Integer) As Boolean
            Return column >= 1 AndAlso column <= MapWidth AndAlso row >= 1 AndAlso row <= MapHeight
        End Function

        Private Sub PrepareSavedGame(saved As SavedGame)
            Using buffers As New DXSound.LoadSoundBuffers
                For index As Integer = 1 To saved.ChallAmount
                    Dim guard As chall = saved.Guards(index)
                    If guard.IsMaster Then
                        Dim health As Integer = guard.A
                        guard.PrepareMaster(saved.HasKilledBrutus, saved.HasKilledBrutus2, saved.HasKilledMouse, buffers)
                        guard.PlaceMaster(saved.px, saved.py, saved.NumAlert)
                        guard.A = health
                    End If
                Next
                If saved.IsWaitingForMachine OrElse saved.HasTurnedOffMachine Then
                    saved.BigBlastSound = buffers.CreateFlat(DXSound.SoundPath & "\bigblast.wav")
                End If
                If saved.IsEscapingFromBomb Then
                    saved.BombAlarmSound = buffers.CreateFlat(DXSound.SoundPath & "\bombalarm.wav")
                End If
                PrepareSavedOccupancy(saved)
                buffers.TransferOwnership()
            End Using
        End Sub

        Private Sub PrepareSavedOccupancy(saved As SavedGame)
            saved.Occupancy = New OpponentPositions(saved.Guards)
            RepairSavedSupplyOpponentMarkers(saved)
            Dim boss As chall = saved.Guards(1)
            If Not boss.IsMaster Then Return

            ' Preserve the legacy relocation performed by PlaceMaster. Old opponent
            ' overlays are never terrain, including in saves written with stale markers.
            For column As Integer = 1 To MapWidth
                For row As Integer = 1 To MapHeight
                    If IsOpponentMarker(saved.Terrain(column, row)) Then
                        saved.Terrain(column, row) = 0
                        Dim remaining As chall = saved.Occupancy.Find(column, row, 0)
                        saved.VisibleGrid(column, row) = If(remaining Is Nothing, 0,
                            OpponentMarker(remaining, saved.HasKilledBrutus AndAlso saved.HasKilledBrutus2))
                    End If
                Next
            Next
            Dim occupant As chall = saved.Occupancy.Find(boss.x, boss.y, 0)
            If occupant IsNot Nothing AndAlso saved.VisibleGrid(boss.x, boss.y) = 0 Then
                saved.VisibleGrid(boss.x, boss.y) = OpponentMarker(occupant, saved.HasKilledBrutus AndAlso saved.HasKilledBrutus2)
            End If
        End Sub

        Private Sub RepairSavedSupplyOpponentMarkers(saved As SavedGame)
            For column As Integer = &H2B To &H2F
                For row As Integer = &HB5 To &HBD
                    If saved.Terrain(column, row) <> 4 AndAlso saved.Terrain(column, row) <> 0 Then Continue For
                    Dim visible As Integer = saved.VisibleGrid(column, row)
                    If visible <> 4 AndAlso visible <> 0 AndAlso Not IsOpponentMarker(visible) Then Continue For
                    Dim occupant As chall = saved.Occupancy.Find(column, row, 0)
                    If occupant Is Nothing Then Continue For
                    ' Repair only the overlay. The existence of a previously collected pack may be ambiguous.
                    saved.VisibleGrid(column, row) = OpponentMarker(occupant, saved.HasKilledBrutus AndAlso saved.HasKilledBrutus2)
                Next
            Next
        End Sub

        Private Sub InstallSavedGame(saved As SavedGame)
            ' All reads, allocations and guard sound preparation have finished.
            Me.IsFirstTimeLoading = saved.IsFirstTimeLoading
            Me.IsControling = saved.IsControling
            Me.SControl = saved.SControl
            ResetMindControlTiming()
            Me.WControl = saved.WControl
            Me.AControl = saved.AControl
            Me.UnlimitedHealth = saved.UnlimitedHealth
            Me.UnlimitedBullets = saved.UnlimitedBullets
            Me.h = saved.h
            Me.x = saved.x
            Me.y = saved.y
            Me.Swrd = saved.Swrd
            Me.Bullets = saved.Bullets
            Me.Accuracy = saved.Accuracy
            Me.WinX = saved.WinX
            Me.WinY = saved.WinY
            Me.px = saved.px
            Me.py = saved.py
            Me.ch = saved.ch
            Me.HasKey = saved.HasKey
            Me.WorkedPanel = saved.WorkedPanel
            Me.Points = saved.Points
            Me.bombs = saved.bombs
            Me.KeyX = saved.KeyX
            Me.KeyY = saved.KeyY
            Me.PanelX = saved.PanelX
            Me.PanelY = saved.PanelY
            Me.IsFightingLast = saved.IsFightingLast
            Me.HasKilledBrutus = saved.HasKilledBrutus
            Me.WH = saved.WH
            Me.MineX = saved.MineX
            Me.MineY = saved.MineY
            Me.BlewUpMineControl = saved.BlewUpMineControl
            Me.ALaser = saved.ALaser
            Me.short_2 = saved.short_2
            Me.short_3 = saved.short_3
            Me.IsDoingGMissile = saved.IsDoingGMissile
            ' Legacy saves record the missile and its delay, but no partial movement interval.
            missileElapsedTicks = 0
            SuspendMissileTiming()
            Me.GSpeed = saved.GSpeed
            Me.GFront = saved.GFront
            Me.IsInWater = saved.IsInWater
            Me.WDepth = saved.WDepth
            ' The legacy format records depth and water presence, but not resting or inactivity.
            Me.IsResting = Me.IsInWater AndAlso Me.WDepth = 0
            Me.DidNotSwim = 0
            ResetWaterTiming()
            Me.SubPX = saved.SubPX
            Me.SubPY = saved.SubPY
            Me.DoingReflector = saved.DoingReflector
            ' Legacy saves retain the active flag but contain no elapsed reflector time.
            ResetReflectorTiming()
            Me.GX = saved.GX
            Me.GY = saved.GY
            Me.RCount = saved.RCount
            Me.IsWaitingForMachine = saved.IsWaitingForMachine
            Me.CMachine = saved.CMachine
            machineCountdown = Nothing
            Me.HasShutDownCard = saved.HasShutDownCard
            Me.DisableTeleports = saved.DisableTeleports
            Me.NumAlert = saved.NumAlert
            Me.ChallNum = saved.ChallNum
            Me.ChallAmount = saved.ChallAmount
            Me.WPos = saved.WPos
            Me.HasTurnedOffMachine = saved.HasTurnedOffMachine
            Me.HasBlownUpMachine = saved.HasBlownUpMachine
            Me.MachineX = saved.MachineX
            Me.MachineY = saved.MachineY
            Me.ExitX = saved.ExitX
            Me.ExitY = saved.ExitY
            Me.EBomb = saved.EBomb
            escapeCountdown = Nothing
            Me.IsEscapingFromBomb = saved.IsEscapingFromBomb
            Me.HasMainKey = saved.HasMainKey
            Me.HasKilledMouse = saved.HasKilledMouse
            Me.HasKilledBrutus2 = saved.HasKilledBrutus2
            RestoreSupplyRestockTiming(saved.SGen)
            THConstVars.Difficulty = saved.Difficulty
            Me.Weapons = saved.Weapons
            Me.challs = saved.Guards
            Me.CGrid = saved.Visited
            Me.Grid = saved.VisibleGrid
            Me.BGrid = saved.Terrain
            opponentIndex = saved.Occupancy
            indexedRoster = Me.challs
            If saved.BigBlastSound IsNot Nothing Then Me.BigBlastSound = saved.BigBlastSound
            If saved.BombAlarmSound IsNot Nothing Then Me.BombAlarmSound = saved.BombAlarmSound
        End Sub

        Private Class SavedGame
            Public IsFirstTimeLoading As Boolean
            Public IsControling As Boolean
            Public SControl As Integer
            Public WControl As Long
            Public AControl As Integer
            Public UnlimitedHealth As Boolean
            Public UnlimitedBullets As Boolean
            Public h As Integer
            Public x As Integer
            Public y As Integer
            Public Swrd As Integer
            Public Bullets As Integer
            Public Accuracy As Integer
            Public WinX As Integer
            Public WinY As Integer
            Public px As Integer
            Public py As Integer
            Public ch As Integer
            Public HasKey As Boolean
            Public WorkedPanel As Boolean
            Public Points As Integer
            Public bombs As Integer
            Public KeyX As Integer
            Public KeyY As Integer
            Public PanelX As Integer
            Public PanelY As Integer
            Public IsFightingLast As Boolean
            Public HasKilledBrutus As Boolean
            Public WH As Integer
            Public MineX As Integer
            Public MineY As Integer
            Public BlewUpMineControl As Boolean
            Public ALaser As Integer
            Public short_2 As Integer
            Public short_3 As Integer
            Public IsDoingGMissile As Boolean
            Public GSpeed As Integer
            Public GFront As Integer
            Public IsInWater As Boolean
            Public WDepth As Integer
            Public SubPX As Integer
            Public SubPY As Integer
            Public DoingReflector As Boolean
            Public GX As Integer
            Public GY As Integer
            Public RCount As Integer
            Public IsWaitingForMachine As Boolean
            Public CMachine As Integer
            Public HasShutDownCard As Boolean
            Public DisableTeleports As Boolean
            Public NumAlert As Integer
            Public ChallNum As Integer
            Public ChallAmount As Integer
            Public WPos As Integer
            Public HasTurnedOffMachine As Boolean
            Public HasBlownUpMachine As Boolean
            Public MachineX As Integer
            Public MachineY As Integer
            Public ExitX As Integer
            Public ExitY As Integer
            Public EBomb As Integer
            Public IsEscapingFromBomb As Boolean
            Public HasMainKey As Boolean
            Public HasKilledMouse As Boolean
            Public HasKilledBrutus2 As Boolean
            Public SGen As Integer
            Public Difficulty As Single
            Public Visited As Single(,)
            Public Terrain As Integer(,)
            Public VisibleGrid As Integer(,)
            Public Occupancy As OpponentPositions
            Public Weapons(WeaponSlotCount - 1) As String
            Public Guards As chall()
            Public BigBlastSound As DirectSoundSecondaryBuffer8
            Public BombAlarmSound As DirectSoundSecondaryBuffer8
        End Class

        Private Class LegacySaveReader
            Private ReadOnly input As StreamReader
            Private ReadOnly token As New StringBuilder()
            ' WriteLine emits signed integers, finite Singles, Boolean literals and short weapon names.
            Private Const MaxTokenLength As Integer = 32
            Private lastSeparator As Integer

            Public Sub New(input As StreamReader)
                Me.input = input
            End Sub

            Private Function ReadToken() As String
                token.Clear()
                Dim character As Integer = input.Read()
                While character <> -1 AndAlso character <> 44 AndAlso character <> 13 AndAlso character <> 10
                    If token.Length = MaxTokenLength Then Throw InvalidField()
                    token.Append(ChrW(character))
                    character = input.Read()
                End While
                lastSeparator = character
                If character = 13 AndAlso input.Peek() = 10 Then input.Read()
                If token.Length = 0 Then Throw InvalidField()
                Return token.ToString()
            End Function

            Public Function ReadBoolean() As Boolean
                Select Case ReadToken()
                    Case "#TRUE#"
                        Return True
                    Case "#FALSE#"
                        Return False
                    Case Else
                        Throw InvalidField()
                End Select
            End Function

            Public Function ReadInteger() As Integer
                Dim value As Integer
                If Not Integer.TryParse(ReadToken(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, value) Then Throw InvalidField()
                Return value
            End Function

            Public Function ReadLong() As Long
                Dim value As Long
                If Not Long.TryParse(ReadToken(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, value) Then Throw InvalidField()
                Return value
            End Function

            Public Function ReadSingle() As Single
                Dim value As Single
                If Not Single.TryParse(ReadToken(), NumberStyles.Float, CultureInfo.InvariantCulture, value) OrElse
                    Single.IsNaN(value) OrElse Single.IsInfinity(value) Then Throw InvalidField()
                Return value
            End Function

            Public Function ReadWeapon() As String
                Dim value As String = ReadToken()
                If value.Length < 2 OrElse value(0) <> """"c OrElse value(value.Length - 1) <> """"c Then Throw InvalidField()
                Return value.Substring(1, value.Length - 2)
            End Function

            Public Function ReadNeedleFlag() As Boolean
                Dim value As String = ReadToken()
                If value = "#TRUE#" Then Return True
                If value = "#FALSE#" Then Return False
                Dim count As Integer
                If Not Integer.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, count) Then Throw InvalidField()
                Return count <> 0
            End Function

            Public Sub RequireEndOfFile()
                If lastSeparator = 44 OrElse input.Peek() <> -1 Then
                    Throw New InvalidDataException("The save has extra data after the map.")
                End If
            End Sub

            Private Shared Function InvalidField() As InvalidDataException
                Return New InvalidDataException("The save is incomplete or contains an invalid field.")
            End Function
        End Class

        Private Function file_save_click() As Boolean
            Dim wasRunning As Boolean = Timer1.Enabled
            disableGameLoop()
            Try
                If Not Me.IsFull OrElse Me.IsFightingLast Then
                    Try
                        DXSound.PlaySound(Me.AccessDeniedSound, True, False)
                    Catch ex As COMException
                        Debug.WriteLine(ex)
                    End Try
                    Return False
                End If

                Dim slot As String
                Using cue As New DXSound.LoadSoundBuffers
                    Dim prompt As DirectSoundSecondaryBuffer8 = PlaySaveCue(cue, "nsavegame1.wav")
                    Try
                        slot = Interaction.InputBox("slot (1-3):", "Save Game", "", -1, -1)
                    Finally
                        StopSaveCue(prompt)
                    End Try
                End Using
                If slot = "" Then Return False

                Try
                    Dim slotNumber As Double = Conversion.Val(slot)
                    If slot.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 OrElse slotNumber <= 0 OrElse slotNumber >= 4 Then
                        ShowSaveFailure("Enter a save slot from 1 to 3.")
                        Return False
                    End If
                    Dim destination As String = Path.Combine(Addendums.FilePath, "thsave" & slot & ".ths")
                    Using cue As New DXSound.LoadSoundBuffers
                        Dim progress As DirectSoundSecondaryBuffer8 = PlaySaveCue(cue, "nsavegame2.wav")
                        ' Own the loop so releasing it also ends playback if Stop fails.
                        Dim click As DirectSoundSecondaryBuffer8 = Nothing
                        Try
                            Try
                                click = cue.CreateFlat(DXSound.SoundPath & "\click.wav")
                                DXSound.PlaySound(click, True, True)
                            Catch ex As COMException
                                Debug.WriteLine(ex)
                            End Try
                            WriteSaveTransaction(destination, AddressOf SerializeSave)
                        Finally
                            StopSaveCue(click)
                            StopSaveCue(progress)
                        End Try
                    End Using
                Catch ex As Exception When IsSaveFailure(ex)
                    ShowSaveFailure("The saved game could not be written." & Environment.NewLine & ex.Message)
                    Return False
                End Try

                Try
                    Me.NLS(DXSound.string_0 & "\nsavegame3.wav", False)
                    Me.NStop = True
                Catch ex As COMException
                    ' The save is already committed and remains successful if playback fails.
                    Debug.WriteLine(ex)
                End Try
                Return True
            Finally
                Timer1.Enabled = wasRunning
            End Try
        End Function

        Private Function PlaySaveCue(cue As DXSound.LoadSoundBuffers, name As String) As DirectSoundSecondaryBuffer8
            Dim buffer As DirectSoundSecondaryBuffer8 = Nothing
            Try
                buffer = cue.Create(DXSound.string_0 & "\" & name, CONST_DSBCAPSFLAGS.DSBCAPS_CTRLFREQUENCY)
                buffer.SetFrequency(Me.CurrentFreq)
                DXSound.PlaySound(buffer, True, False)
            Catch ex As COMException
                Debug.WriteLine(ex)
            End Try
            Return buffer
        End Function

        Private Shared Sub StopSaveCue(buffer As DirectSoundSecondaryBuffer8)
            If buffer Is Nothing Then Return
            Try
                buffer.Stop()
            Catch ex As COMException
                Debug.WriteLine(ex)
            End Try
        End Sub

        Private Sub ShowSaveFailure(message As String)
            MessageBox.Show(Me, message, "Save Game", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Sub

        Private Shared Function IsSaveFailure(ex As Exception) As Boolean
            Return TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse
                TypeOf ex Is System.Security.SecurityException OrElse TypeOf ex Is Win32Exception OrElse
                TypeOf ex Is ArgumentException OrElse TypeOf ex Is OverflowException OrElse
                TypeOf ex Is InvalidCastException OrElse TypeOf ex Is InvalidOperationException OrElse
                TypeOf ex Is NullReferenceException OrElse TypeOf ex Is IndexOutOfRangeException
        End Function

        <DllImport("kernel32.dll", CharSet:=CharSet.Unicode, ExactSpelling:=True, SetLastError:=True)>
        Private Shared Function MoveFileExW(existingPath As String, newPath As String, flags As Integer) As Boolean
        End Function

        Private Const MoveFileReplaceExisting As Integer = 1

        Private Shared Sub WriteSaveTransaction(destination As String, serialize As Action(Of Integer))
            Dim replacing As Boolean = File.Exists(destination)
            Dim tempPath As String = Path.Combine(Path.GetDirectoryName(destination), ".treasure-hunt-" & Guid.NewGuid().ToString("N") & ".tmp")
            Dim ownsTemporaryFile As Boolean = False
            Try
                Using reservation As New FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None)
                    ownsTemporaryFile = True
                End Using

                Dim fileNumber As Integer = FileSystem.FreeFile()
                FileSystem.FileOpen(fileNumber, tempPath, OpenMode.Output, OpenAccess.Write, OpenShare.LockReadWrite)
                Try
                    serialize(fileNumber)
                Finally
                    FileSystem.FileClose(fileNumber)
                End Try

                ' The legacy writer closes into the OS cache. Flush the completed file through that cache.
                Using completed As New FileStream(tempPath, FileMode.Open, FileAccess.Write, FileShare.None)
                    completed.Flush(True)
                End Using

                ' No cross-volume copy fallback. A newly occupied slot is left alone.
                Dim flags As Integer = If(replacing, MoveFileReplaceExisting, 0)
                If Not MoveFileExW(tempPath, destination, flags) Then
                    Throw New Win32Exception(Marshal.GetLastWin32Error())
                End If
                ownsTemporaryFile = False
            Finally
                If ownsTemporaryFile Then
                    Try
                        File.Delete(tempPath)
                    Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse
                                               TypeOf ex Is System.Security.SecurityException
                        Debug.WriteLine(ex)
                    End Try
                End If
            End Try
        End Sub

        Private Sub SerializeSave(fileNumber As Integer)
            Dim num As Integer
            Dim num2 As Integer
            FileSystem.WriteLine(fileNumber, New Object() {Me.IsFirstTimeLoading})
            Dim x As Integer = Me.x
            num = 1
            Do While (num <= x)
                Dim y As Integer = Me.y
                num2 = 1
                Do While (num2 <= y)
                    FileSystem.WriteLine(fileNumber, New Object() {Me.CGrid(num, num2)})
                    num2 = ((num2 + 1))
                Loop
                num = ((num + 1))
            Loop
            FileSystem.WriteLine(fileNumber, New Object() {Me.IsControling, Me.SControl, Me.WControl, Me.AControl})
            FileSystem.WriteLine(fileNumber, New Object() {Me.UnlimitedHealth, Me.UnlimitedBullets, Me.h, Me.x, Me.y, Me.Swrd, Me.Bullets, Me.Accuracy, Me.WinX, Me.WinY, Me.px, Me.py, Me.ch, Me.HasKey, Me.WorkedPanel, Me.Points, Me.bombs, Me.KeyX, Me.KeyY, Me.PanelX, Me.PanelY, Me.IsFightingLast, Me.HasKilledBrutus})
            FileSystem.WriteLine(fileNumber, New Object() {Me.WH, Me.MineX, Me.MineY, Me.BlewUpMineControl, Me.ALaser, Me.short_2, Me.short_3, Me.IsDoingGMissile, Me.GSpeed, Me.GFront, Me.IsInWater, Me.WDepth, Me.SubPX, Me.SubPY, Me.DoingReflector, Me.GX, Me.GY, Me.RCount})
            FileSystem.WriteLine(fileNumber, New Object() {Me.IsWaitingForMachine, Me.CMachine, Me.HasShutDownCard, Me.DisableTeleports, Me.NumAlert, Me.ChallNum, Me.ChallAmount, Me.WPos, Me.HasTurnedOffMachine, Me.HasBlownUpMachine, Me.MachineX, Me.MachineY, Me.ExitX, Me.ExitY, Me.EBomb, Me.IsEscapingFromBomb})
            FileSystem.WriteLine(fileNumber, New Object() {Me.HasMainKey, Me.HasKilledMouse, Me.HasKilledBrutus2, Me.SGen, THConstVars.Difficulty})
            Dim num7 As Integer = (Information.UBound(Me.Weapons, 1))
            num = 0
            Do While (num <= num7)
                FileSystem.WriteLine(fileNumber, New Object() {Me.Weapons(num)})
                num = ((num + 1))
            Loop
            Dim num8 As Integer = (Information.UBound(Me.challs, 1))
            num = 1
            Do While (num <= num8)
                FileSystem.WriteLine(fileNumber, New Object() {Me.challs(num).A, Me.challs(num).IsFighting, Me.challs(num).x, Me.challs(num).y, Me.challs(num).CSeconds, Me.challs(num).HSeconds, Me.challs(num).IsDeadValid, Me.challs(num).IsMaster, Me.challs(num).HasKey, Me.challs(num).HasFoundOnce, Me.challs(num).IsBeingControled, Me.challs(num).IsPoisoned, Me.challs(num).NumOfNeedles})
                num = ((num + 1))
            Loop
            Dim num9 As Integer = Me.x
            num = 1
            Do While (num <= num9)
                Dim y As Integer = Me.y
                num2 = 1
                Do While (num2 <= y)
                    FileSystem.WriteLine(fileNumber, New Object() {Me.BGrid(num, num2)})
                    num2 = ((num2 + 1))
                Loop
                num = ((num + 1))
            Loop
        End Sub

        Private Sub FindPassage(ByRef Optional OnlyDoPassage As Boolean = False)
            Dim x As Integer
            Dim y As Integer
            Dim num5 As Integer
            Dim num6 As Integer
            If inMindOfGuard() Then
                x = Me.challs(CInt(Me.WControl)).x
                y = Me.challs(CInt(Me.WControl)).y
            Else
                x = Me.px
                y = Me.py
            End If
            Dim passageWest As Boolean = Me.GetPassageWest
            Dim passageEast As Boolean = Me.GetPassageEast
            Dim passageSouth As Boolean = Me.GetPassageSouth
            Dim passageNorth As Boolean = Me.GetPassageNorth
            Dim passageCurrent As Boolean = Me.GetPassageCurrent
            Dim doorWest As Boolean = IsDoorInRange(WalkDirection.west)
            Dim doorEast As Boolean = IsDoorInRange(WalkDirection.east)
            Dim doorSouth As Boolean = IsDoorInRange(WalkDirection.south)
            Dim doorNorth As Boolean = IsDoorInRange(WalkDirection.north)
            If passageCurrent Then
                Dim cX As Integer = ((x - 1))
                Dim num4 As Integer = ((x + 1))
                If (Not Me.GetBlock(cX, y) And Not Me.GetBlock(num4, y)) Then
                    num5 = ((x - 1))
                    num6 = 0
                    DXSound.smethod_1(Me.PassageSound(1), False, True, num5, y, num6)
                    num6 = ((x + 1))
                    num5 = 0
                    DXSound.smethod_1(Me.PassageSound(2), False, True, num6, y, num5)
                    Return
                End If
                num6 = ((y - 1))
                num5 = ((y + 1))
                If (Not Me.GetBlock(x, num6) And Not Me.GetBlock(x, num5)) Then
                    num4 = ((y + 1))
                    cX = 0
                    DXSound.smethod_1(Me.PassageSound(1), False, True, x, num4, cX)
                    num6 = ((y - 1))
                    num5 = 0
                    DXSound.smethod_1(Me.PassageSound(2), False, True, x, num6, num5)
                    Return
                End If
            End If
            If passageWest Then
                num6 = ((x - 1))
                num5 = 0
                DXSound.smethod_1(Me.PassageSound(1), False, True, num6, y, num5)
            Else
                Me.PassageSound(1).Stop()
            End If
            If passageEast Then
                num6 = ((x + 1))
                num5 = 0
                DXSound.smethod_1(Me.PassageSound(2), False, True, num6, y, num5)
            Else
                Me.PassageSound(2).Stop()
            End If
            If passageSouth Then
                num6 = ((y + 1))
                num5 = 0
                DXSound.smethod_1(Me.PassageSound(3), False, True, x, num6, num5)
            Else
                Me.PassageSound(3).Stop()
            End If
            If passageNorth Then
                num6 = ((y - 1))
                num5 = 0
                DXSound.smethod_1(Me.PassageSound(4), False, True, x, num6, num5)
            Else
                Me.PassageSound(4).Stop()
            End If
            If Not OnlyDoPassage Then
                If doorWest Then
                    num6 = ((x - 1))
                    num5 = 0
                    DXSound.smethod_1(Me.DoorSound(1), False, True, num6, y, num5)
                Else
                    Me.DoorSound(1).Stop()
                End If
                If doorEast Then
                    num6 = ((x + 1))
                    num5 = 0
                    DXSound.smethod_1(Me.DoorSound(2), False, True, num6, y, num5)
                Else
                    Me.DoorSound(2).Stop()
                End If
                If doorSouth Then
                    num6 = ((y + 1))
                    num5 = 0
                    DXSound.smethod_1(Me.DoorSound(3), False, True, x, num6, num5)
                Else
                    Me.DoorSound(3).Stop()
                End If
                If doorNorth Then
                    num6 = ((y - 1))
                    num5 = 0
                    DXSound.smethod_1(Me.DoorSound(4), False, True, x, num6, num5)
                Else
                    Me.DoorSound(4).Stop()
                End If
            End If
        End Sub

        Private Sub FireRemoteControlMissile()
            If Not Me.IsDoingGMissile Then
                If (Me.short_2 > 0) Then
                    If Not Me.UnlimitedBullets Then
                        Me.short_2 = ((Me.short_2 - 1))
                    End If
                    Dim bCloseFirst As Boolean = True
                    Dim bLoopSound As Boolean = False
                    Dim performEffects As Boolean = False
                    Dim x As Integer = 0
                    Dim y As Integer = 0
                    Dim dVolume As String = ""
                    Dim waitTillDone As Boolean = False
                    DXSound.PlaySound(Me.GLaunchSound, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
                    Me.GX = Me.px
                    Me.GY = Me.py
                    Me.GFront = 0
                    Me.GSpeed = 6
                    missileElapsedTicks = 0
                    missileLastTimestamp = Stopwatch.GetTimestamp()
                    Me.IsDoingGMissile = True
                End If
            Else
                Me.IsDoingGMissile = False
                Me.GExplodeMissile()
            End If
        End Sub

        Private Sub GChangeSpeed(ByRef dir_Renamed As String)
            If (dir_Renamed = "u") Then
                If ((Me.GSpeed - 1) < 0) Then
                    Me.GSpeed = 0
                Else
                    Me.GSpeed = ((Me.GSpeed - 1))
                End If
            End If
            If (dir_Renamed = "d") Then
                If ((Me.GSpeed + 1) > 10) Then
                    Me.GSpeed = 10
                Else
                    Me.GSpeed = ((Me.GSpeed + 1))
                End If
            End If
            missileElapsedTicks = 0
            missileLastTimestamp = Stopwatch.GetTimestamp()
            Dim gSpeed As Long = Me.GSpeed
            Me.VoiceNumber(gSpeed)
            Me.GSpeed = (gSpeed)
        End Sub

        Private Function GenerateMenu(ByRef intro As String, ByRef menu_Renamed As String, ByRef Optional StartPos As Integer = 0) As Integer
            Dim hasSaid As Boolean = False
            Dim array As String() = Strings.Split(menu_Renamed, "|", -1, CompareMethod.Binary)
            Dim num2 As Integer = (Information.UBound(array, 1))
            Me.NStop = False
            If (intro <> "") Then
                Me.NLS((DXSound.string_0 & "\" & intro), True)
            End If
            Me.MenuPos = StartPos
            If (Me.MenuPos < 0) Then
                Me.MenuPos = 0
            End If
            Do While (Not DXInput.isFirstPress(SharpDX.DirectInput.Key.Return))
                If DXInput.isFirstPress(SharpDX.DirectInput.Key.Up) Or DXInput.isFirstPress(SharpDX.DirectInput.Key.Left) Then
                    Me.MenuPos = ((Me.MenuPos - 1))
                    hasSaid = False
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.Down) Or DXInput.isFirstPress(SharpDX.DirectInput.Key.Right) Then
                    Me.MenuPos = ((Me.MenuPos + 1))
                    hasSaid = False
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.Home) Then
                    Me.MenuPos = 0
                    hasSaid = False
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.End) Then
                    Me.MenuPos = num2
                    hasSaid = False
                End If
                If (Me.MenuPos < 0) Then
                    Me.MenuPos = num2
                End If
                If (Me.MenuPos > num2) Then
                    Me.MenuPos = 0
                End If
                If Not hasSaid Then
                    Me.NLS((DXSound.string_0 & "\" & array(Me.MenuPos)), False)
                    hasSaid = True
                End If
                Application.DoEvents()
            Loop
            Me.NStop = True
            Return ((Me.MenuPos + 1))
        End Function

        Private Sub RestoreSupplyRestockTiming(progress As Integer)
            ' The legacy save records progress from zero to 60,000 callbacks.
            Me.SGen = Math.Max(0, Math.Min(SupplyRestockProgressSteps, progress))
            supplyRestockElapsedTicks = CLng(Me.SGen) * Stopwatch.Frequency * SupplyRestockSeconds \ SupplyRestockProgressSteps
            supplyRestockLastTimestamp = Nothing
        End Sub

        Private Sub GenHealth(timestamp As Long)
            If supplyRestockLastTimestamp.HasValue Then
                Dim elapsed As Long = timestamp - supplyRestockLastTimestamp.Value
                If elapsed >= 0 AndAlso elapsed <= Stopwatch.Frequency * SupplyRestockStallMilliseconds \ 1000 Then
                    supplyRestockElapsedTicks += elapsed
                End If
            End If
            supplyRestockLastTimestamp = timestamp

            Dim duration As Long = Stopwatch.Frequency * SupplyRestockSeconds
            If supplyRestockElapsedTicks < duration Then
                Me.SGen = CInt(supplyRestockElapsedTicks * SupplyRestockProgressSteps \ duration)
            Else
                ' Preserve ordinary jitter beyond the threshold. At most one batch is due.
                supplyRestockElapsedTicks -= duration
                Me.SGen = CInt(supplyRestockElapsedTicks * SupplyRestockProgressSteps \ duration)
                Dim positions As OpponentPositions = CurrentOpponentPositions()
                Dim num As Integer = &H2B
                Do While True
                    Dim num2 As Integer = &HB5
                    Do
                        Me.BGrid(num, num2) = 4
                        Dim occupant As chall = positions.Find(num, num2, 0)
                        Me.Grid(num, num2) = If(occupant Is Nothing, 4,
                            OpponentMarker(occupant, Me.HasKilledBrutus AndAlso Me.HasKilledBrutus2))
                        num2 = ((num2 + 1))
                    Loop While (num2 <= &HBD)
                    num = ((num + 1))
                    If (num > &H2F) Then
                        Dim file As String = "r1.wav"
                        Dim rWait As Boolean = False
                        DXSound.Radio(file, rWait)
                        Return
                    End If
                Loop
            End If
        End Sub

        Public Function GetBGrid(ByRef x As Integer, ByRef y As Integer) As Integer
            Return (Math.Round(Conversion.Val(Conversions.ToString(CInt(Me.BGrid(x, y))))))
        End Function

        Private Function GetBlock(ByRef CX As Integer, ByRef CY As Integer) As Boolean
            Dim flag As Boolean
            If ((((CX < 1) Or (CX > Me.x)) Or (CY < 1)) Or (CY > Me.y)) Then
                Return True
            End If
            Dim num As Integer = Me.BGrid(CX, CY)
            If Not (((num <> Me.Wall) And (num <> Me.ClosedDoor)) And (num <> Me.LockedDoor)) Then
                flag = True
            End If
            Return flag
        End Function

        Public Function GetChall(ByVal ID As Long) As Object
            Return Me.challs(CInt(ID))
        End Function

        Private Function GetChallBlock(ByRef CX As Integer, ByRef CY As Integer) As Boolean
            Dim flag As Boolean
            If ((((CX < 1) Or (CX > Me.x)) Or (CY < 1)) Or (CY > Me.y)) Then
                Return True
            End If
            Dim num As Integer = Me.BGrid(CX, CY)
            If Not (((((num <> Me.Water) And (num <> Me.Wall)) And (num <> Me.ClosedDoor)) And (num <> Me.LockedDoor)) And (num <> Me.Mine)) Then
                flag = True
            End If
            Return flag
        End Function

        Private Function GetDoor(ByRef x As Integer, ByRef y As Integer) As Boolean
            Dim flag As Boolean
            If ((Me.BGrid(x, y) = Me.ClosedDoor) Or (Me.BGrid(x, y) = Me.LockedDoor)) Then
                flag = True
            End If
            Return flag
        End Function

        Private Function GetDoorBlock(ByRef x As Integer, ByRef y As Integer) As Boolean
            Dim flag As Boolean
            If (Me.BGrid(x, y) = Me.Wall) Then
                flag = True
            End If
            Return flag
        End Function

        Private Function IsDoorInRange(a As WalkDirection) As Boolean
            Dim x As Integer
            Dim y As Integer
            If inMindOfGuard() Then
                x = Me.challs(CInt(Me.WControl)).x
                y = Me.challs(CInt(Me.WControl)).y
            Else
                x = Me.px
                y = Me.py
            End If
            For i As Integer = 1 To 5
                Select Case a
                    Case WalkDirection.north
                        y += 1
                        Exit Select
                    Case WalkDirection.south
                        y -= 1
                        Exit Select
                    Case WalkDirection.east
                        x += 1
                        Exit Select
                    Case WalkDirection.west
                        x -= 1
                        Exit Select
                End Select
                If x < 1 Or x > Me.x Or y < 1 Or y > Me.y Then
                    Return False
                End If
                If GetDoorBlock(x, y) Then
                    Return False
                End If
                If GetDoor(x, y) Then
                    Return True
                End If
            Next i
            Return False
        End Function

        Public Function GetGrid(ByRef x As Integer, ByRef y As Integer) As Integer
            Return (Math.Round(Conversion.Val(Conversions.ToString(CInt(Me.Grid(x, y))))))
        End Function

        Private Function GetPassage(ByRef x As Integer, ByRef y As Integer) As Boolean
            Dim flag As Boolean
            If ((Me.BGrid(x, y) = Me.PassageMarker) Or (Me.BGrid(x, y) = Me.OpenDoor)) Then
                flag = True
            End If
            Return flag
        End Function

        Private Function GetPassageCurrent() As Boolean
            If Not Me.IsControling Then
                Return Me.GetPassage(Me.px, Me.py)
            End If
            Return Me.GetPassage(Me.challs(CInt(Me.WControl)).x, Me.challs(CInt(Me.WControl)).y)
        End Function

        Private Function GetPassageEast() As Boolean
            Dim x As Integer
            Dim y As Integer
            Dim flag As Boolean
            If Me.IsControling Then
                x = Me.challs(CInt(Me.WControl)).x
                y = Me.challs(CInt(Me.WControl)).y
            Else
                x = Me.px
                y = Me.py
            End If
            Dim num3 As Integer = 1
            Do While (((x + num3)) <= Me.x)
                Dim cX As Integer = ((x + num3))
                If Me.GetBlock(cX, y) Then
                    Return flag
                End If
                cX = ((x + num3))
                If Me.GetPassage(cX, y) Then
                    Return True
                End If
                num3 = ((num3 + 1))
                If (num3 > 5) Then
                    Return flag
                End If
            Loop
            Return flag
        End Function

        Private Function GetPassageNorth() As Boolean
            Dim x As Integer
            Dim y As Integer
            Dim flag As Boolean
            If Me.IsControling Then
                x = Me.challs(CInt(Me.WControl)).x
                y = Me.challs(CInt(Me.WControl)).y
            Else
                x = Me.px
                y = Me.py
            End If
            Dim num3 As Integer = 1
            Do While (((y - num3)) >= 1)
                Dim cY As Integer = ((y - num3))
                If Me.GetBlock(x, cY) Then
                    Return flag
                End If
                cY = ((y - num3))
                If Me.GetPassage(x, cY) Then
                    Return True
                End If
                num3 = ((num3 + 1))
                If (num3 > 5) Then
                    Return flag
                End If
            Loop
            Return flag
        End Function

        Private Function GetPassageSouth() As Boolean
            Dim x As Integer
            Dim y As Integer
            Dim flag As Boolean
            If Me.IsControling Then
                x = Me.challs(CInt(Me.WControl)).x
                y = Me.challs(CInt(Me.WControl)).y
            Else
                x = Me.px
                y = Me.py
            End If
            Dim num3 As Integer = 1
            Do While (((y + num3)) <= Me.y)
                Dim cY As Integer = ((y + num3))
                If Me.GetBlock(x, cY) Then
                    Return flag
                End If
                cY = ((y + num3))
                If Me.GetPassage(x, cY) Then
                    Return True
                End If
                num3 = ((num3 + 1))
                If (num3 > 5) Then
                    Return flag
                End If
            Loop
            Return flag
        End Function

        Private Function GetPassageWest() As Boolean
            Dim x As Integer
            Dim y As Integer
            Dim flag As Boolean
            If Me.IsControling Then
                x = Me.challs(CInt(Me.WControl)).x
                y = Me.challs(CInt(Me.WControl)).y
            Else
                x = Me.px
                y = Me.py
            End If
            Dim num3 As Integer = 1
            Do While (((x - num3)) >= 1)
                Dim cX As Integer = ((x - num3))
                If Me.GetBlock(cX, y) Then
                    Return flag
                End If
                cX = ((x - num3))
                If Me.GetPassage(cX, y) Then
                    Return True
                End If
                num3 = ((num3 + 1))
                If (num3 > 5) Then
                    Return flag
                End If
            Loop
            Return flag
        End Function

        Public Sub GExplodeMissile(Optional playAtPlayerCoords As Boolean = False)
            Dim whereToPlayX As Integer = GX
            Dim whereToPlayY As Integer = GY
            If playAtPlayerCoords Then
                whereToPlayX = px
                whereToPlayY = py
            End If
            Dim num2 As Integer
            Me.IsDoingGMissile = False
            If Me.Grid(Me.GX, Me.GY) = Me.short_1 Then
                ' The moving missile is drawn over the terrain in Grid only.
                Me.Grid(Me.GX, Me.GY) = Me.BGrid(Me.GX, Me.GY)
            End If
            If (Me.BGrid(Me.GX, Me.GY) = Me.Water) Then
                num2 = 0
                DXSound.smethod_1(Me.JumpInWaterSound, True, False, whereToPlayX, whereToPlayY, num2)
                Me.Grid(Me.GX, Me.GY) = Me.Water
            Else
                Dim num3 As Integer
                num2 = 0
                DXSound.smethod_1(Me.GExplodeSound, True, False, whereToPlayX, whereToPlayY, num2)
                If (((Me.Grid(Me.GX, Me.GY) = Me.Wall) Or (Me.Grid(Me.GX, Me.GY) = Me.ClosedDoor)) Or (Me.Grid(Me.GX, Me.GY) = Me.LockedDoor)) Then
                    num2 = 0
                    DXSound.smethod_1(Me.DestroyWallSound, True, False, Me.GX, Me.GY, num2)
                    Me.Grid(Me.GX, Me.GY) = Me.PassageMarker
                    Me.BGrid(Me.GX, Me.GY) = Me.PassageMarker
                End If
                If (Me.BGrid(Me.GX, Me.GY) <> Me.Machine) Then
                    Dim num As Integer = 0
                    Do
                        If (((Me.GY + num)) <= Me.y) Then
                            num2 = ((Me.GY + num))
                            If Me.IsChall(Me.GX, num2) Then
                                num3 = 50
                                Me.HarmChall(num3, Me.GX, ((Me.GY + num)))
                            End If
                            num3 = ((Me.GY + num))
                            If Me.GetBlock(Me.GX, num3) Then
                                num2 = ((Me.GY + num))
                                Me.AllThingReplace(Me.GX, num2, Me.PassageMarker)
                                num3 = ((Me.GY + num))
                                num2 = 0
                                DXSound.smethod_1(Me.DestroyWallSound, False, False, Me.GX, num3, num2)
                            End If
                        End If
                        If (((Me.GY - num)) >= 1) Then
                            num3 = ((Me.GY - num))
                            If Me.IsChall(Me.GX, num3) Then
                                num2 = 50
                                Me.HarmChall(num2, Me.GX, ((Me.GY - num)))
                            End If
                            num3 = ((Me.GY - num))
                            If Me.GetBlock(Me.GX, num3) Then
                                num2 = ((Me.GY - num))
                                Me.AllThingReplace(Me.GX, num2, Me.PassageMarker)
                                num3 = ((Me.GY - num))
                                num2 = 0
                                DXSound.smethod_1(Me.DestroyWallSound, False, False, Me.GX, num3, num2)
                            End If
                        End If
                        If (((Me.GX + num)) <= Me.x) Then
                            num3 = ((Me.GX + num))
                            If Me.IsChall(num3, Me.GY) Then
                                num2 = 50
                                Me.HarmChall(num2, ((Me.GX + num)), Me.GY)
                            End If
                            num3 = ((Me.GX + num))
                            If Me.GetBlock(num3, Me.GY) Then
                                num2 = ((Me.GX + num))
                                Me.AllThingReplace(num2, Me.GY, Me.PassageMarker)
                                num3 = ((Me.GX + num))
                                num2 = 0
                                DXSound.smethod_1(Me.DestroyWallSound, False, False, num3, Me.GY, num2)
                            End If
                        End If
                        If (((Me.GX - num)) >= 1) Then
                            num3 = ((Me.GX - num))
                            If Me.IsChall(num3, Me.GY) Then
                                num2 = 50
                                Me.HarmChall(num2, ((Me.GX - num)), Me.GY)
                            End If
                            num3 = ((Me.GX - num))
                            If Me.GetBlock(num3, Me.GY) Then
                                num2 = ((Me.GX - num))
                                Me.AllThingReplace(num2, Me.GY, Me.PassageMarker)
                                num3 = ((Me.GX - num))
                                num2 = 0
                                DXSound.smethod_1(Me.DestroyWallSound, False, False, num3, Me.GY, num2)
                            End If
                        End If
                        Application.DoEvents()
                        num = ((num + 1))
                    Loop While (num <= 10)
                End If
                If ((Me.Grid(Me.GX, Me.GY) = Me.Machine) Or (Me.BGrid(Me.GX, Me.GY) = Me.Machine)) Then
                    If Not Me.HasTurnedOffMachine Then
                        Return
                    End If
                    THConstVars.CannotDoKeydown = True
                    Me.MachineExplodeSound = DXSound.LoadSound((DXSound.SoundPath & "\m3.wav"))
                    Dim bCloseFirst As Boolean = True
                    Dim bLoopSound As Boolean = False
                    Dim performEffects As Boolean = False
                    num3 = 0
                    num2 = 0
                    Dim dVolume As String = ""
                    Dim waitTillDone As Boolean = False
                    DXSound.PlaySound(Me.MachineExplodeSound, bCloseFirst, bLoopSound, performEffects, num3, num2, dVolume, waitTillDone)
                    Me.HasBlownUpMachine = True
                    waitTillDone = True
                    performEffects = False
                    bLoopSound = False
                    num3 = 0
                    num2 = 0
                    dVolume = ""
                    bCloseFirst = False
                    DXSound.PlaySound(Me.TeleportSound, waitTillDone, performEffects, bLoopSound, num3, num2, dVolume, bCloseFirst)
                    Me.directSoundSecondaryBuffer8_5 = DXSound.LoadSound((DXSound.SoundPath & "\mm1.wav"))
                    Me.px = 10
                    Me.py = 110
                    waitTillDone = True
                    performEffects = False
                    bLoopSound = False
                    num3 = 0
                    num2 = 0
                    dVolume = ""
                    bCloseFirst = False
                    DXSound.PlaySound(Me.directSoundSecondaryBuffer8_5, waitTillDone, performEffects, bLoopSound, num3, num2, dVolume, bCloseFirst)
                    Me.directSoundSecondaryBuffer8_6 = DXSound.LoadSound((DXSound.SoundPath & "\mm6.wav"))
                    Me.directSoundSecondaryBuffer8_1 = DXSound.LoadSound((DXSound.SoundPath & "\chall10.wav"))
                    Me.BigBlastSound = DXSound.LoadSound((DXSound.SoundPath & "\bigblast.wav"))
                    Me.BombAlarmSound = DXSound.LoadSound((DXSound.SoundPath & "\bombalarm.wav"))
                    Do While (Me.directSoundSecondaryBuffer8_5.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                        Application.DoEvents()
                    Loop
                    waitTillDone = True
                    performEffects = False
                    bLoopSound = False
                    num3 = 0
                    num2 = 0
                    dVolume = ""
                    bCloseFirst = False
                    DXSound.PlaySound(Me.directSoundSecondaryBuffer8_1, waitTillDone, performEffects, bLoopSound, num3, num2, dVolume, bCloseFirst)
                    Me.challs(1).TurnIntoMaster()

                    Do While (Me.directSoundSecondaryBuffer8_1.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                        Application.DoEvents()
                    Loop
                    escapeCountdown = Nothing
                    Me.IsEscapingFromBomb = True
                    num3 = 0
                    Me.AllThingReplace(Me.GX, Me.GY, num3)
                    Me.IsFightingLast = True
                    Do While (Me.directSoundSecondaryBuffer8_5.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                        Application.DoEvents()
                    Loop
                    Me.StartMusic()
                    dVolume = "r10.wav"
                    waitTillDone = True
                    DXSound.Radio(dVolume, waitTillDone)
                    THConstVars.CannotDoKeydown = False
                End If
                ' A direct hit on a mine guard still clears that tile.
                If Me.Grid(Me.GX, Me.GY) = Me.MineGuard Then
                    num3 = 0
                    Me.AllThingReplace(Me.GX, Me.GY, num3)
                End If
            End If
        End Sub

        Private NotInheritable Class RecruitmentWave
            Public ReadOnly Quota As Integer
            Public ReadOnly LastIndex As Integer
            Public ReadOnly Caller As chall
            Public ReadOnly YieldAfterCandidate As Boolean
            Public NextIndex As Integer = 1
            Public Recruited As Integer
            Public CandidateInProgress As Boolean

            Public Sub New(quota As Integer, lastIndex As Integer, caller As chall, yieldAfterCandidate As Boolean)
                Me.Quota = quota
                Me.LastIndex = lastIndex
                Me.Caller = caller
                Me.YieldAfterCandidate = yieldAfterCandidate
            End Sub
        End Class

        Friend Sub RecruitGuards(quota As Integer, Optional caller As chall = Nothing,
                                 Optional yieldAfterCandidate As Boolean = False)
            ' Preserve depth-first execution: a child wave and its caller's attack finish
            ' before the parent pumps messages or advances its cursor.
            ' Only combat can add a child, and another request needs the alert latch
            ' to be rearmed by a death or disengagement. No work is deferred to later frames.
            If recruitmentDispatchActive Then Throw New InvalidOperationException("Reentrant guard recruitment dispatch.")

            recruitmentDispatchActive = True
            Try
                Dim pending As New Stack(Of RecruitmentWave)
                PushRecruitmentWave(pending, quota, caller, yieldAfterCandidate)
                While pending.Count > 0
                    Dim wave As RecruitmentWave = pending.Peek()
                    If wave.CandidateInProgress Then
                        wave.CandidateInProgress = False
                        If wave.YieldAfterCandidate Then Application.DoEvents()
                    End If
                    If wave.NextIndex > wave.LastIndex Then
                        pending.Pop()
                        If wave.Caller IsNot Nothing Then wave.Caller.FinishAttack()
                        Continue While
                    End If

                    Dim index As Integer = wave.NextIndex
                    wave.NextIndex += 1
                    wave.CandidateInProgress = True
                    If index = 5 OrElse wave.Recruited >= wave.Quota Then Continue While

                    Dim guard As chall = Me.challs(index)
                    If guard.A <= 0 Then Continue While

                    wave.Recruited += 1
                    MoveReinforcement(guard)
                    If guard.AdvanceActivation() Then
                        Dim childQuota As Integer = guard.BeginAttack()
                        If childQuota > 0 Then
                            PushRecruitmentWave(pending, childQuota, guard, True)
                        Else
                            guard.FinishAttack()
                        End If
                    End If
                End While
            Finally
                recruitmentDispatchActive = False
            End Try
        End Sub

        Private Sub PushRecruitmentWave(pending As Stack(Of RecruitmentWave), quota As Integer,
                                        caller As chall, yieldAfterCandidate As Boolean)
            Dim lastIndex As Integer = If(caller Is Nothing, Me.challs.GetUpperBound(0), Me.ChallAmount)
            pending.Push(New RecruitmentWave(quota, lastIndex, caller, If(caller Is Nothing, yieldAfterCandidate, True)))
            If caller IsNot Nothing Then
                Me.HasCalledMore = True
                caller.PlayRecruitmentCues()
            End If
        End Sub

        Private Sub MoveReinforcement(guard As chall)
            Dim flag As Boolean
            Dim thing As Integer
            RestoreOpponentTile(guard)
            Select Case (1.0! + Conversion.Int(CSng((4.0! * VBMath.Rnd))))
                Case 1.0!
                    thing = ((Me.px - 1))
                    If Not Me.GetChallBlock(thing, Me.py) Then
                        guard.x = ((Me.px - 1))
                        guard.y = Me.py
                        flag = True
                    End If
                    Exit Select
                Case 2.0!
                    thing = ((Me.px + 1))
                    If Not Me.GetChallBlock(thing, Me.py) Then
                        guard.x = ((Me.px + 1))
                        guard.y = Me.py
                        flag = True
                    End If
                    Exit Select
                Case 3.0!
                    thing = ((Me.py - 1))
                    If Not Me.GetChallBlock(Me.px, thing) Then
                        guard.x = Me.px
                        guard.y = ((Me.py - 1))
                        flag = True
                    End If
                    Exit Select
                Case 4.0!
                    thing = ((Me.py + 1))
                    If Not Me.GetChallBlock(Me.px, thing) Then
                        guard.x = Me.px
                        guard.y = ((Me.py + 1))
                        flag = True
                    End If
                    Exit Select
            End Select
            If Not flag Then
                guard.x = Me.px
                guard.y = Me.py
            End If
            RefreshOpponent(guard, showMarker:=False)
        End Sub

        Public Sub HarmChall(ByRef amount As Integer, ByVal Optional x As Integer = 0, ByVal Optional y As Integer = 0)
            DamageGuards(amount, x, y, livingOnly:=False)
        End Sub

        Friend Sub HitOpponentsOnSquare(amount As Integer, column As Integer, row As Integer)
            DamageGuards(amount, column, row, livingOnly:=True)
        End Sub

        Private Sub DamageGuards(amount As Integer, x As Integer, y As Integer, livingOnly As Boolean)
            If Me.challs Is Nothing Then Return

            If ((x = 0) And (y = 0)) Then
                x = Me.px
                y = Me.py
            End If
            Dim challAmount As Integer = Math.Min(Me.ChallAmount, Me.challs.GetUpperBound(0))
            Dim i As Integer = 1
            Do While (i <= challAmount)
                Dim guard As chall = Me.challs(i)
                If guard IsNot Nothing AndAlso guard.x = x AndAlso guard.y = y AndAlso i <> Me.WControl AndAlso
                    (Not livingOnly OrElse (guard.IsLivingOpponent AndAlso Not guard.IsBeingControled)) Then
                    guard.ChallHit(amount)
                    If guard.A > 0 Then
                        Exit Do
                    End If
                End If
                i = ((i + 1))
            Loop
        End Sub

        Private Sub InitGame()
            Dim num As Integer
            Dim num2 As Integer
            Dim bCloseFirst As Boolean = True
            Dim bLoopSound As Boolean = False
            Dim performEffects As Boolean = False
            Dim x As Integer = 0
            Dim y As Integer = 0
            Dim dVolume As String = ""
            Dim waitTillDone As Boolean = False
            DXSound.PlaySound(Me.directSoundSecondaryBuffer8_0, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
            Me.WPos = 0
            Me.ChallNum = 1
            VBMath.Randomize()
            Me.h = 500
            Me.Swrd = 1
            Me.Bullets = 100
            Me.Accuracy = 0
            'Me.Grid = New Short((Me.x + 1) - 1, (Me.y + 1) - 1) {}
            'Me.BGrid = New Short((Me.x + 1) - 1, (Me.y + 1) - 1) {}
            'Me.CGrid = New Single((Me.x + 1) - 1, (Me.y + 1) - 1) {}
            Dim num5 As Integer = Me.x
            num = 1
            Do While (num <= num5)
                Dim num6 As Integer = (Math.Round(Conversion.Int(CDbl((CDbl(Me.y) / 4)))))
                num2 = 1
                Do While (num2 <= num6)
                    System.Diagnostics.Debug.WriteLine("inputting " & num & " " & num2)
                    Me.Grid(num, num2) = Me.Mine
                    Application.DoEvents()
                    num2 = ((num2 + 1))
                Loop
                num = ((num + 1))
            Loop
            Dim num7 As Integer = Me.x
            num = 1
            Do While (num <= num7)
                Dim num8 As Integer = (Math.Round(Conversion.Int(CDbl((CDbl(Me.y) / 10)))))
                num2 = 1
                Do While (num2 <= num8)
                    System.Diagnostics.Debug.WriteLine(num & "," & num2)
                    Me.Grid(num, num2) = 0
                    Application.DoEvents()
                    num2 = ((num2 + 1))
                Loop
                num = ((num + 1))
            Loop
            Me.Grid(5, 70) = Me.MineGuard
            Me.Grid(5, &H47) = Me.MineGuard
            Me.MachineX = 2
            Me.MachineY = 2
            Me.Grid(Me.MachineX, Me.MachineY) = Me.Machine
            Me.ExitX = Me.MachineX
            Me.ExitY = Me.MachineY
            Me.MineX = 140
            Me.MineY = 70
            Me.Grid(Me.MineX, Me.MineY) = Me.MineControl
            Me.BuildWalls()
            System.Diagnostics.Debug.WriteLine("Done building walls")
            Me.WinX = 200
            Me.WinY = 70
            Me.Grid(Me.WinX, Me.WinY) = Me.Treasure
            Me.KeyX = (Math.Round(Conversion.Int(CDbl((CDbl(Me.x) / 3)))))
            Me.KeyY = (Math.Round(Conversion.Int(CDbl(((CDbl(Me.y) / 10) / 2)))))
            Me.Grid(Me.KeyX, Me.KeyY) = Me.Key
            Me.PanelX = ((Me.x - 1))
            Me.PanelY = ((Me.y - 1))
            Me.Grid(Me.PanelX, Me.PanelY) = Me.ControlPanel
            Dim num9 As Integer = Me.x
            num = 1
            Do While (num <= num9)
                Dim num10 As Integer = Me.y
                num2 = 1
                Do While (num2 <= num10)
                    Me.BGrid(num, num2) = (Math.Round(Conversion.Val(Conversions.ToString(CInt(Me.Grid(num, num2))))))
                    Application.DoEvents()
                    num2 = ((num2 + 1))
                Loop
                num = ((num + 1))
            Loop
            Me.px = 3
            Me.py = &H67
            Me.SetChalls()
            Me.InitVars()

            Do While (Me.directSoundSecondaryBuffer8_0.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                Application.DoEvents()
            Loop
            Me.StartMusic()
        End Sub

        <DebuggerStepThrough>
        Private Sub InitializeComponent()
            Me.components = New System.ComponentModel.Container()
            Me.ProgressBar1 = New System.Windows.Forms.ProgressBar()
            Me.Timer1 = New System.Windows.Forms.Timer(Me.components)
            Me.SuspendLayout()
            '
            'ProgressBar1
            '
            Me.ProgressBar1.Location = New System.Drawing.Point(172, 121)
            Me.ProgressBar1.Name = "ProgressBar1"
            Me.ProgressBar1.Size = New System.Drawing.Size(611, 41)
            Me.ProgressBar1.TabIndex = 0
            Me.ProgressBar1.Visible = False
            '
            'Timer1
            '
            Me.Timer1.Enabled = False
            Me.Timer1.Interval = frameTime
            '
            'mainFRM
            '
            Me.AutoScaleBaseSize = New System.Drawing.Size(5, 13)
            Me.BackColor = System.Drawing.SystemColors.Control
            Me.ClientSize = New System.Drawing.Size(924, 312)
            Me.Controls.Add(Me.ProgressBar1)
            Me.Cursor = System.Windows.Forms.Cursors.Default
            Me.Font = New System.Drawing.Font("Arial", 8.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
            Me.Location = New System.Drawing.Point(11, 30)
            Me.Name = "mainFRM"
            Me.RightToLeft = System.Windows.Forms.RightToLeft.No
            Me.Text = "The Hunt"
            Me.ResumeLayout(False)

        End Sub

        Private Sub InitVars()
            Dim index As Integer = 0
            Do
                Me.Weapons(index) = ""
                index = ((index + 1))
            Loop While (index <= 6)
            Dim wName As String = "gun"
            Dim pos As Integer = 0
            Me.SetWeapon(wName, pos)
            wName = "sword"
            pos = 0
            Me.SetWeapon(wName, pos)
            wName = "bombs"
            pos = 0
            Me.SetWeapon(wName, pos)
            Me.UnlimitedHealth = False
            Me.UnlimitedBullets = False
            Me.ch = 0
            Me.HasKey = False
            Me.WorkedPanel = False
            Me.Points = 0
            Me.bombs = 3
            Me.IsFightingLast = False
            Me.HasKilledBrutus = False
            Me.BlewUpMineControl = False
            Me.ALaser = 0
            Me.short_2 = 0
            Me.short_3 = 0
            Me.IsDoingGMissile = False
            Me.IsInWater = False
            Me.IsResting = False
            Me.DidNotSwim = 0
            ResetWaterTiming()
            Me.WDepth = 0
            Me.SubPX = 0
            Me.SubPY = 0
            Me.DoingReflector = False
            ResetReflectorTiming()
            Me.IsWaitingForMachine = False
            Me.CMachine = 180
            machineCountdown = Nothing
            Me.HasShutDownCard = False
            Me.NumAlert = 0
            Me.HasTurnedOffMachine = False
            Me.HasBlownUpMachine = False
            Me.EBomb = 90
            escapeCountdown = Nothing
            Me.IsEscapingFromBomb = False
            Me.HasMainKey = False
            Me.HasKilledMouse = False
            Me.HasKilledBrutus2 = False
            RestoreSupplyRestockTiming(0)
            Me.IsControling = False
            Me.SControl = 0
            ResetMindControlTiming()
            Me.AControl = 0
            Me.WControl = 0
        End Sub

        ' The map marker is a display overlay. Weapon eligibility comes from the
        ' living guards on that square, in the same roster order as HarmChall.
        Private NotInheritable Class OpponentPositions
            Private ReadOnly cells As New Dictionary(Of Integer, chall)

            Public Sub New(roster As chall())
                If roster Is Nothing Then Return
                For Each guard As chall In roster
                    If guard Is Nothing Then Continue For
                    guard.OccupancyCell = -1
                    guard.OccupancyNext = Nothing
                    Track(guard)
                Next
            End Sub

            Private Shared Function Cell(column As Integer, row As Integer) As Integer
                Return column * (MapHeight + 1) + row
            End Function

            Public Sub Track(guard As chall)
                Dim destination As Integer = -1
                If guard.IsLivingOpponent AndAlso IsMapPosition(guard.x, guard.y) Then
                    destination = Cell(guard.x, guard.y)
                End If
                Dim previous As Integer = guard.OccupancyCell
                If destination = previous Then Return

                If previous >= 0 Then
                    Dim first As chall = cells(previous)
                    If first Is guard Then
                        If guard.OccupancyNext Is Nothing Then
                            cells.Remove(previous)
                        Else
                            cells(previous) = guard.OccupancyNext
                        End If
                    Else
                        While first.OccupancyNext IsNot guard
                            first = first.OccupancyNext
                        End While
                        first.OccupancyNext = guard.OccupancyNext
                    End If
                End If

                guard.OccupancyCell = destination
                guard.OccupancyNext = Nothing
                If destination >= 0 Then
                    cells.TryGetValue(destination, guard.OccupancyNext)
                    cells(destination) = guard
                End If
            End Sub

            Public Function Find(column As Integer, row As Integer, excludedSlot As Long,
                                 Optional includeMissionOpponents As Boolean = True) As chall
                If Not IsMapPosition(column, row) Then Return Nothing
                Dim candidate As chall = Nothing
                cells.TryGetValue(Cell(column, row), candidate)
                Dim selected As chall = Nothing
                While candidate IsNot Nothing
                    If candidate.IsLivingOpponent AndAlso Not candidate.IsBeingControled AndAlso
                        (includeMissionOpponents OrElse Not candidate.IsMaster) AndAlso
                        candidate.OpponentSlot <> excludedSlot AndAlso candidate.x = column AndAlso candidate.y = row AndAlso
                        (selected Is Nothing OrElse candidate.OpponentSlot < selected.OpponentSlot) Then
                        selected = candidate
                    End If
                    candidate = candidate.OccupancyNext
                End While
                Return selected
            End Function
        End Class

        Private Function CurrentOpponentPositions() As OpponentPositions
            If indexedRoster IsNot Me.challs OrElse opponentIndex Is Nothing Then
                opponentIndex = New OpponentPositions(Me.challs)
                indexedRoster = Me.challs
            End If
            Return opponentIndex
        End Function

        Private Function OpponentMarker(guard As chall, ratEncounter As Boolean) As Integer
            If guard.IsMaster Then Return If(ratEncounter, Me.Mouse, Me.JamesBrutus)
            Return If(guard.OpponentSlot = 5, Me.ChallWithKey, Me.challenger)
        End Function

        Friend Sub RefreshOpponent(guard As chall, Optional showMarker As Boolean = True)
            Dim positions As OpponentPositions = CurrentOpponentPositions()
            positions.Track(guard)
            If showMarker AndAlso Not guard.IsLivingOpponent Then
                RestoreOpponentTile(guard)
                Return
            End If
            If showMarker AndAlso Not guard.IsBeingControled AndAlso IsMapPosition(guard.x, guard.y) Then
                Me.Grid(guard.x, guard.y) = OpponentMarker(guard, Me.HasKilledBrutus AndAlso Me.HasKilledBrutus2)
            End If
        End Sub

        Friend Sub RestoreOpponentTile(guard As chall)
            If Not IsMapPosition(guard.x, guard.y) Then Return
            Dim occupant As chall = CurrentOpponentPositions().Find(guard.x, guard.y, guard.OpponentSlot)
            Me.Grid(guard.x, guard.y) = If(occupant Is Nothing, Me.BGrid(guard.x, guard.y),
                                          OpponentMarker(occupant, Me.HasKilledBrutus AndAlso Me.HasKilledBrutus2))
        End Sub

        Private Function IsOpponentMarker(tile As Integer) As Boolean
            Return tile = Me.challenger OrElse tile = Me.Mouse OrElse tile = Me.JamesBrutus OrElse tile = Me.ChallWithKey
        End Function

        Private Function AudientTile(column As Integer, row As Integer, ByRef terrain As Integer) As Integer
            terrain = Me.BGrid(column, row)
            If IsOpponentMarker(terrain) Then terrain = 0
            Dim tile As Integer = Me.Grid(column, row)
            If IsOpponentMarker(tile) Then tile = terrain
            Dim guard As chall = CurrentOpponentPositions().Find(column, row, Me.WControl)
            If guard IsNot Nothing Then Return OpponentMarker(guard, Me.HasKilledBrutus AndAlso Me.HasKilledBrutus2)
            Return tile
        End Function

        Public Function IsChall(ByVal x As Integer, ByVal y As Integer) As Boolean
            If Not IsMapPosition(x, y) Then Return False

            Return IsOpponentMarker(Me.Grid(x, y))
        End Function

        Private Sub LoadAllSounds()
            Me.CurrentFreq = Conversions.ToInteger(Interaction.GetSetting(Addendums.AppTitle, "Config", "SRate", Conversions.ToString(&HAC44)))
            Me.CFootstepSound = DXSound.smethod_0((DXSound.SoundPath & "\challstep.wav"), 2.0!, 30)
            Me.NeedleLaunchSound = DXSound.LoadSound((DXSound.SoundPath & "\needlelaunch.wav"))
            Me.NeedleHitSound = DXSound.LoadSound((DXSound.SoundPath & "\needlehit.wav"))
            Me.CaughtSound = DXSound.smethod_0((DXSound.SoundPath & "\caught.wav"), 2.0!, 30)
            Me.LockDoorSound = DXSound.smethod_0((DXSound.SoundPath & "\doorlock.wav"), 2.0!, 30)
            Me.UnlockDoorSound = DXSound.smethod_0((DXSound.SoundPath & "\doorunlock.wav"), 2.0!, 30)
            Me.ShieldSound = DXSound.LoadSound((DXSound.SoundPath & "\shield.wav"))
            Me.EmptySound = DXSound.LoadSound((DXSound.SoundPath & "\empty.wav"))
            Me.TargetSound = DXSound.LoadSound((DXSound.SoundPath & "\target.wav"))
            Me.RadioSound = DXSound.LoadSound((DXSound.SoundPath & "\r2.wav"))
            Dim index As Integer = 1
            Do
                Me.PassageSound(index) = DXSound.smethod_0((DXSound.SoundPath & "\passageopening.wav"), 2.0!, 30)
                Me.DoorSound(index) = DXSound.smethod_0((DXSound.SoundPath & "\door.wav"), 2.0!, 30)
                Application.DoEvents()
                index = ((index + 1))
            Loop While (index <= 4)
            Me.ControlLaunchSound = DXSound.LoadSound((DXSound.SoundPath & "\wcontrol.wav"))
            Me.ControlHitSound = DXSound.LoadSound((DXSound.SoundPath & "\wcontrolhit.wav"))
            Me.OpenDoorSound = DXSound.smethod_0((DXSound.SoundPath & "\opendoor.wav"), 3.0!, 30)
            Me.CloseDoorSound = DXSound.smethod_0((DXSound.SoundPath & "\closedoor.wav"), 3.0!, 30)
            Me.directSoundSecondaryBuffer8_2 = DXSound.LoadSound((DXSound.SoundPath & "\fbeep.wav"))
            Me.MachineSound = DXSound.LoadSound((DXSound.SoundPath & "\m1.wav"))
            Me.MachineTurnOffSound = DXSound.LoadSound((DXSound.SoundPath & "\m2.wav"))
            Me.BombBeepSound = DXSound.LoadSound((DXSound.SoundPath & "\lastbeep.wav"))
            Me.directSoundSecondaryBuffer8_4 = DXSound.LoadSound((DXSound.SoundPath & "\rbeep.wav"))
            Me.ReflectorSound = DXSound.LoadSound((DXSound.SoundPath & "\reflector.wav"))
            Me.TurnKnobSound = DXSound.LoadSound((DXSound.SoundPath & "\knob.wav"))
            Me.GetSound = DXSound.LoadSound((DXSound.SoundPath & "\obtain.wav"))
            Me.NNumber = DXSound.LoadSound((DXSound.NumPath & "\0.wav"))
            Me.NLoadSuccessfulSound = DXSound.LoadSound((DXSound.string_0 & "\nloadsuccessful.wav"))
            Me.BackgroundSound = DXSound.LoadSound((DXSound.SoundPath & "\background.wav"))
            Me.BackgroundSound.SetVolume(Conversions.ToInteger(Interaction.GetSetting(Addendums.AppTitle, "Config", "Vol", Conversions.ToString(-1600))))
            Me.DisChestSound = DXSound.LoadSound((DXSound.SoundPath & "\chall6.wav"))
            Me.AccessDeniedSound = DXSound.LoadSound((DXSound.SoundPath & "\denied.wav"))
            Me.DestroyWallSound = DXSound.smethod_0((DXSound.SoundPath & "\destroywall.wav"), 2.0!, 30)
            Me.BeepSound = DXSound.LoadSound((DXSound.SoundPath & "\beep.wav"))
            Me.VaultUpSound = DXSound.LoadSound((DXSound.SoundPath & "\openvault.wav"))
            Me.BackToVaultSound = DXSound.LoadSound((DXSound.SoundPath & "\back2vault.wav"))
            Me.BreathSound = DXSound.LoadSound((DXSound.SoundPath & "\breath.wav"))
            Me.SwimSound = DXSound.LoadSound((DXSound.SoundPath & "\swim.wav"))
            Me.WaterSound = DXSound.LoadSound((DXSound.SoundPath & "\water.wav"))
            Me.JumpInWaterSound = DXSound.smethod_0((DXSound.SoundPath & "\jumpinwater.wav"), 2.0!, 30)
            Me.WorkedPanelSound = DXSound.LoadSound((DXSound.SoundPath & "\panel.wav"))
            Me.WallCrashSound = DXSound.LoadSound((DXSound.SoundPath & "\wallcrash.wav"))
            Me.PickUpHealthSound = DXSound.LoadSound((DXSound.SoundPath & "\energy.wav"))
            Me.AlarmSound = DXSound.LoadSound((DXSound.SoundPath & "\alarm.wav"))
            Me.TeleportSound = DXSound.LoadSound((DXSound.SoundPath & "\teleport.wav"))
            Me.CharHitSound = DXSound.smethod_0((DXSound.SoundPath & "\chargrunt.wav"), 2.0!, 30)
            Me.CharDieSound = DXSound.LoadSound((DXSound.SoundPath & "\chardie.wav"))
            Me.SwingSwordSound = DXSound.LoadSound((DXSound.SoundPath & "\swingsword.wav"))
            Me.GunSound = DXSound.LoadSound((DXSound.SoundPath & "\gun.wav"))
            Me.DuelSound = DXSound.LoadSound((DXSound.SoundPath & "\battle.wav"))
            Me.DuelSound.SetVolume(Conversions.ToInteger(Interaction.GetSetting(Addendums.AppTitle, "Config", "Vol", Conversions.ToString(-1600))))
            Me.Footstep1Sound = DXSound.LoadSound((DXSound.SoundPath & "\footstep.wav"))
            Me.Footstep2Sound = DXSound.LoadSound((DXSound.SoundPath & "\footstep2.wav"))
            Me.PickUpSWeaponSound = DXSound.LoadSound((DXSound.SoundPath & "\pweapon1.wav"))
            Me.LaserGunSound = DXSound.LoadSound((DXSound.SoundPath & "\sweapon2.wav"))
            Me.GLaunchSound = DXSound.LoadSound((DXSound.SoundPath & "\sweapon1.wav"))
            Me.GExplodeSound = DXSound.smethod_0((DXSound.SoundPath & "\explodemissile.wav"), 2.0!, 30)
            Me.directSoundSecondaryBuffer8_3 = DXSound.smethod_0((DXSound.SoundPath & "\gmove.wav"), 2.0!, 30)
        End Sub

        Private Sub LockUnlockDoor()
            If keyDownDisabled() Then
                Exit Sub
            End If
            Dim num As Integer
            If ((Me.px - 1) > 0) Then
                num = ((Me.px - 1))
                Me.LOUD(num, Me.py)
            End If
            If ((Me.px + 1) < Me.x) Then
                num = ((Me.px + 1))
                Me.LOUD(num, Me.py)
            End If
            If ((Me.py - 1) > 0) Then
                num = ((Me.py - 1))
                Me.LOUD(Me.px, num)
            End If
            If ((Me.py + 1) < Me.y) Then
                num = ((Me.py + 1))
                Me.LOUD(Me.px, num)
            End If
        End Sub

        Private Sub LookInDir(a As WalkDirection)
            If keyDownDisabled() Then
                Exit Sub
            End If
            Dim num As Integer
            Dim num2 As Integer
            Dim flag As Boolean
            Dim gX As Integer
            Dim gY As Integer
            Dim num5 As Integer
            Dim flag2 As Boolean
            Dim num6 As Long
            If Me.IsDoingGMissile Then
                gX = Me.GX
                gY = Me.GY
            ElseIf inMindOfGuard() Then
                gX = Me.challs(CInt(Me.WControl)).x
                gY = Me.challs(CInt(Me.WControl)).y
            Else
                gX = Me.px
                gY = Me.py
            End If
            Me.NStop = False
            If a = WalkDirection.north Then
                Do While (num5 < 20)
                    num5 = ((num5 + 1))
                    If Not IsMapPosition(gX, gY + num5) Then
                        AnnounceInvalidDirection()
                        Return
                    End If
                    num = AudientTile(gX, ((gY + num5)), num2)
                    If ((num > 0) And (num <> Me.PassageMarker)) Then
                        flag2 = True
                        Me.NLS(Conversions.ToString(Operators.ConcatenateObject((DXSound.string_0 & "\"), NewLateBinding.LateIndexGet(Me.stuff, New Object() {num}, Nothing))), flag2)
                        If Not Me.NStop Then
                            If (((num2 <> 0) And (num2 <> num)) And (num2 <> Me.PassageMarker)) Then
                                flag2 = True
                                Me.NLS((DXSound.string_0 & "\and.wav"), flag2)
                                If Me.NStop Then
                                    Return
                                End If
                                flag2 = True
                                Me.NLS(Conversions.ToString(Operators.ConcatenateObject((DXSound.string_0 & "\"), NewLateBinding.LateIndexGet(Me.stuff, New Object() {num2}, Nothing))), flag2)
                                If Me.NStop Then
                                    Return
                                End If
                            End If
                            num6 = num5
                            Me.VoiceNumber(num6)
                            num5 = (num6)
                            If Not Me.NStop Then
                                Me.NumWait()

                                If Not Me.NStop Then
                                    flag2 = False
                                    Me.NLS((DXSound.string_0 & "\ntfeet.wav"), flag2)
                                    Me.NStop = True
                                End If
                            End If
                        End If
                        Return
                    End If
                    Application.DoEvents()
                Loop
                flag2 = False
                Me.NLS(Conversions.ToString(Operators.ConcatenateObject((DXSound.string_0 & "\"), NewLateBinding.LateIndexGet(Me.stuff, New Object() {0}, Nothing))), flag2)
                flag = True
            End If
            If a = WalkDirection.south Then
                Do While (num5 < 20)
                    num5 = ((num5 + 1))
                    If Not IsMapPosition(gX, gY - num5) Then
                        AnnounceInvalidDirection()
                        Return
                    End If
                    num = AudientTile(gX, ((gY - num5)), num2)
                    If ((num > 0) And (num <> Me.PassageMarker)) Then
                        flag2 = True
                        Me.NLS(Conversions.ToString(Operators.ConcatenateObject((DXSound.string_0 & "\"), NewLateBinding.LateIndexGet(Me.stuff, New Object() {num}, Nothing))), flag2)
                        If Not Me.NStop Then
                            If (((num2 <> 0) And (num2 <> num)) And (num2 <> Me.PassageMarker)) Then
                                flag2 = True
                                Me.NLS((DXSound.string_0 & "\and.wav"), flag2)
                                If Me.NStop Then
                                    Return
                                End If
                                flag2 = True
                                Me.NLS(Conversions.ToString(Operators.ConcatenateObject((DXSound.string_0 & "\"), NewLateBinding.LateIndexGet(Me.stuff, New Object() {num2}, Nothing))), flag2)
                                If Me.NStop Then
                                    Return
                                End If
                            End If
                            num6 = num5
                            Me.VoiceNumber(num6)
                            num5 = (num6)
                            If Not Me.NStop Then
                                Me.NumWait()

                                If Not Me.NStop Then
                                    flag2 = False
                                    Me.NLS((DXSound.string_0 & "\ntfeet.wav"), flag2)
                                    Me.NStop = True
                                End If
                            End If
                        End If
                        Return
                    End If
                    Application.DoEvents()
                Loop
                flag2 = False
                Me.NLS(Conversions.ToString(Operators.ConcatenateObject((DXSound.string_0 & "\"), NewLateBinding.LateIndexGet(Me.stuff, New Object() {0}, Nothing))), flag2)
                flag = True
            End If
            If a = WalkDirection.west Then
                Do While (num5 < 20)
                    num5 = ((num5 + 1))
                    If Not IsMapPosition(gX - num5, gY) Then
                        AnnounceInvalidDirection()
                        Return
                    End If
                    num = AudientTile(((gX - num5)), gY, num2)
                    If ((num > 0) And (num <> Me.PassageMarker)) Then
                        flag2 = True
                        Me.NLS(Conversions.ToString(Operators.ConcatenateObject((DXSound.string_0 & "\"), NewLateBinding.LateIndexGet(Me.stuff, New Object() {num}, Nothing))), flag2)
                        If Not Me.NStop Then
                            If (((num2 <> 0) And (num2 <> num)) And (num2 <> Me.PassageMarker)) Then
                                flag2 = True
                                Me.NLS((DXSound.string_0 & "\and.wav"), flag2)
                                If Me.NStop Then
                                    Return
                                End If
                                flag2 = True
                                Me.NLS(Conversions.ToString(Operators.ConcatenateObject((DXSound.string_0 & "\"), NewLateBinding.LateIndexGet(Me.stuff, New Object() {num2}, Nothing))), flag2)
                                If Me.NStop Then
                                    Return
                                End If
                            End If
                            num6 = num5
                            Me.VoiceNumber(num6)
                            num5 = (num6)
                            If Not Me.NStop Then
                                Me.NumWait()

                                If Not Me.NStop Then
                                    flag2 = False
                                    Me.NLS((DXSound.string_0 & "\ntfeet.wav"), flag2)
                                    Me.NStop = True
                                End If
                            End If
                        End If
                        Return
                    End If
                    Application.DoEvents()
                Loop
                flag2 = False
                Me.NLS(Conversions.ToString(Operators.ConcatenateObject((DXSound.string_0 & "\"), NewLateBinding.LateIndexGet(Me.stuff, New Object() {0}, Nothing))), flag2)
                flag = True
            End If
            If a = WalkDirection.east Then
                Do While (num5 < 20)
                    num5 = ((num5 + 1))
                    If Not IsMapPosition(gX + num5, gY) Then
                        AnnounceInvalidDirection()
                        Return
                    End If
                    num = AudientTile(((gX + num5)), gY, num2)
                    If ((num > 0) And (num <> Me.PassageMarker)) Then
                        flag2 = True
                        Me.NLS(Conversions.ToString(Operators.ConcatenateObject((DXSound.string_0 & "\"), NewLateBinding.LateIndexGet(Me.stuff, New Object() {num}, Nothing))), flag2)
                        If Not Me.NStop Then
                            If (((num2 <> 0) And (num2 <> num)) And (num2 <> Me.PassageMarker)) Then
                                flag2 = True
                                Me.NLS((DXSound.string_0 & "\and.wav"), flag2)
                                If Me.NStop Then
                                    Return
                                End If
                                flag2 = True
                                Me.NLS(Conversions.ToString(Operators.ConcatenateObject((DXSound.string_0 & "\"), NewLateBinding.LateIndexGet(Me.stuff, New Object() {num2}, Nothing))), flag2)
                                If Me.NStop Then
                                    Return
                                End If
                            End If
                            num6 = num5
                            Me.VoiceNumber(num6)
                            num5 = (num6)
                            If Not Me.NStop Then
                                Me.NumWait()

                                If Not Me.NStop Then
                                    flag2 = False
                                    Me.NLS((DXSound.string_0 & "\ntfeet.wav"), flag2)
                                    Me.NStop = True
                                End If
                            End If
                        End If
                        Return
                    End If
                    Application.DoEvents()
                Loop
                flag2 = False
                Me.NLS(Conversions.ToString(Operators.ConcatenateObject((DXSound.string_0 & "\"), NewLateBinding.LateIndexGet(Me.stuff, New Object() {0}, Nothing))), flag2)
                flag = True
            End If
            If flag Then
                Me.NStop = True
            End If
        End Sub

        Private Sub LOUD(ByRef x As Integer, ByRef y As Integer)
            If Me.HasMainKey Then
                Dim num As Integer
                If (Me.BGrid(x, y) = Me.ClosedDoor) Then
                    num = 0
                    DXSound.smethod_1(Me.LockDoorSound, True, False, x, y, num)
                    Me.AllThingReplace(x, y, Me.LockedDoor)
                ElseIf (Me.BGrid(x, y) = Me.LockedDoor) Then
                    num = 0
                    DXSound.smethod_1(Me.UnlockDoorSound, True, False, x, y, num)
                    Me.AllThingReplace(x, y, Me.ClosedDoor)
                End If
            End If
        End Sub

        <STAThread>
        Public Shared Sub Main()
            Application.Run(New mainFRM)
        End Sub

        Private Sub mainFRM_Closed(ByVal sender As Object, ByVal e As EventArgs)
            Me.ShutDown()
        End Sub

        Private Sub performActions()
            Dim Points As Long
            Dim num7 As Integer = 2
            If (Me.HasDoneInit) Then
                If (DXInput.IsShift()) Then
                    If DXInput.isFirstPress(SharpDX.DirectInput.Key.Up) Then
                        LookInDir(WalkDirection.north)
                        Exit Sub
                    ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.Down) Then
                        LookInDir(WalkDirection.south)
                        Exit Sub
                    ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.Right) Then
                        LookInDir(WalkDirection.east)
                        Exit Sub
                    ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.Left) Then
                        LookInDir(WalkDirection.west)
                        Exit Sub
                    ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.Return) Then
                        LockUnlockDoor()
                        Exit Sub
                    ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.PageUp) Then
                        changeMusicVolume(VolumeAction.mute)
                        Exit Sub
                    ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.PageDown) Then
                        changeMusicVolume(VolumeAction.unmute)
                        Exit Sub
                    End If
                    If DXInput.isKeyHeldDown(SharpDX.DirectInput.Key.Space) Then
                        swim(SwimDirection.south)
                        pressedActionButtonInLastTick = True
                        Exit Sub
                    Else
                        pressedActionButtonInLastTick = False
                    End If
                    Exit Sub
                Else ' If not shift. These keys can be pressed with either the shift key held or released, but the shift action will take priority.
                    If DXInput.isKeyHeldDown(SharpDX.DirectInput.Key.Space) Then
                        swim(SwimDirection.north)
                        Me.UseWeapon()
                        pressedActionButtonInLastTick = True
                        Exit Sub
                    Else
                        pressedActionButtonInLastTick = False
                    End If
                    If DXInput.isFirstPress(SharpDX.DirectInput.Key.Return) Then
                        OpenOrCloseDoor()
                        Exit Sub
                    End If
                    If DXInput.isKeyHeldDown(SharpDX.DirectInput.Key.PageUp) Then
                        changeMusicVolume(VolumeAction.down)
                        Exit Sub
                    ElseIf DXInput.isKeyHeldDown(SharpDX.DirectInput.Key.PageDown) Then
                        changeMusicVolume(VolumeAction.up)
                        Exit Sub
                    End If
                End If
                If DXInput.IsControl() Then
                    If DXInput.isFirstPress(SharpDX.DirectInput.Key.S) Then
                        Me.file_save_click()
                        Exit Sub
                    ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.L) Then
                        System.Diagnostics.Debug.WriteLine("load: Before loadclick")
                        Me.file_load_click()
                        System.Diagnostics.Debug.WriteLine("load: after loadclick")
                        Exit Sub
                    ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.Left) Then
                        Me.ChangeSpeechRate(SpeechRate.slower)
                        Exit Sub
                    ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.Right) Then
                        Me.ChangeSpeechRate(SpeechRate.quicker)
                        Exit Sub
                    End If
                    If Not Me.NStop Then
                        Me.NStop = True
                        Me.NNumber.Stop()
                    End If
                    Exit Sub
                Else ' if not ctrl, for keys that can be pressed with both ctrl and without
                    If DXInput.isFirstPress(SharpDX.DirectInput.Key.S) Then
                        Me.Stats()
                        Exit Sub
                    End If
                End If ' if ctrl
                ' Here, the keys will register no matter which modifiers are held because there is no modifier conflict
                If DXInput.isFirstPress(SharpDX.DirectInput.Key.Escape) Then
                    Me.MainMenu(True)
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.F) Then
                    pauseOrUnpauseGame()
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.D1) Then
                    Me.SwitchToWeapon(0)
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.D2) Then
                    Me.SwitchToWeapon(1)
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.D3) Then
                    Me.SwitchToWeapon(2)
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.D4) Then
                    Me.SwitchToWeapon(3)
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.D5) Then
                    Me.SwitchToWeapon(4)
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.D6) Then
                    Me.SwitchToWeapon(5)
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.D7) Then
                    Me.SwitchToWeapon(6)
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.Z) Then
                    If keyDownDisabled() Then
                        Exit Sub
                    End If
                    Me.VoiceNumber(CLng(Math.Round(CDbl(THConstVars.Difficulty))))
                    Me.NumWait()
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.L) Then
                    SayLocation()
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.I) Then
                    Me.SayInventory()
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.V) Then
                    Me.SayHasVisited()
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.A) Then
                    Me.ReportAmunition(False)
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.B) Then
                    Me.BuyAmunition()
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.T) Then
                    Me.position()
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.P) Then
                    If keyDownDisabled() Then
                        Exit Sub
                    End If
                    If (Me.BGrid(Me.px, Me.py) = Me.ControlPanel) Then
                        Me.ControlPanelWork(True)
                    Else
                        Me.NStop = False
                        Me.NNumber.Stop()
                        Me.VoiceNumber(Me.Points)
                        Me.NStop = True
                    End If
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.H) Then
                    sayHealth()
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.C) Then
                    sayNumAlert()
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.D) Then
                    sayDepth()
                    Exit Sub
                ElseIf DXInput.isFirstPress(SharpDX.DirectInput.Key.R) Then
                    Me.ReturnToStartingPoint()
                    Exit Sub
                End If
                If DXInput.isKeyHeldDown(SharpDX.DirectInput.Key.Left) Then
                    swim(SwimDirection.west)
                    missileCommand(MissileAction.turnLeft)
                    MovePlayer(WalkDirection.west)
                    movedInLastTick = True
                ElseIf DXInput.isKeyHeldDown(SharpDX.DirectInput.Key.Right) Then
                    swim(SwimDirection.east)
                    missileCommand(MissileAction.turnRight)
                    MovePlayer(WalkDirection.east)
                    movedInLastTick = True
                ElseIf DXInput.isKeyHeldDown(SharpDX.DirectInput.Key.Up) Then
                    swim(SwimDirection.up)
                    missileCommand(MissileAction.speedUp)
                    MovePlayer(WalkDirection.north)
                    movedInLastTick = True
                ElseIf DXInput.isKeyHeldDown(SharpDX.DirectInput.Key.Down) Then
                    swim(SwimDirection.down)
                    missileCommand(MissileAction.slowDown)
                    MovePlayer(WalkDirection.south)
                    movedInLastTick = True
                Else
                    movedInLastTick = False
                End If
            End If ' if has done init
        End Sub

        Private Sub mainFRM_Load(ByVal sender As Object, ByVal e As EventArgs)
            Dim num5 As Integer
            Try
                Dim num4 As Integer = 2
                Me.Show()
                Me.BringToFront()
                THF.init(Me)
                THF.F = Me
                Me.CA = 0
                FileSystem.FileOpen(1, (Addendums.FilePath & "\version.dat"), OpenMode.Input, OpenAccess.Default, OpenShare.Default, -1)
                FileSystem.Input(1, Me.AppVersion)
                FileSystem.Reset()
                Interaction.SaveSetting(Addendums.AppTitle, "Data", "Version", Me.AppVersion)
                Me.V = Conversions.ToInteger(Interaction.GetSetting(Addendums.AppTitle, "Config", "Vol", Conversions.ToString(-1600)))
                THF.F.Text = (Addendums.AppTitle & " version " & Me.AppVersion)
                Me.DefCaption = Me.Text
                Me.NStop = True
                THConstVars.CannotDoKeydown = True
                Dim winHandle As Long = Me.Handle.ToInt32
                DXSound.InitDX(winHandle)
                If (isUpdating()) Then
                    THConstVars.CannotDoKeydown = True
                    Exit Sub
                End If
                Me.NNumber = DXSound.LoadSound((DXSound.string_0 & "\reg1.wav"))
                Me.reg()
                Me.NNumber.Stop()
                Me.directSoundSecondaryBuffer8_0 = DXSound.LoadSound((DXSound.string_0 & "\nloading.wav"))
                Me.BPCLogoSound = DXSound.LoadSound((DXSound.SoundPath & "\logo.wav"))
                Dim bCloseFirst As Boolean = True
                Dim bLoopSound As Boolean = False
                Dim performEffects As Boolean = False
                Dim x As Integer = 0
                Dim y As Integer = 0
                Dim dVolume As String = ""
                Dim waitTillDone As Boolean = False
                DXInput.DInputInit(Me.Handle)

                DXSound.PlaySound(Me.BPCLogoSound, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
                Me.IntroSound = modDirectShow.LoadMP3((DXSound.SoundPath & "\trailers\storyline.mp3"))
                Do While Me.BPCLogoSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING And Not (DXInput.isKeyHeldDown(SharpDX.DirectInput.Key.Return) Or DXInput.isKeyHeldDown(SharpDX.DirectInput.Key.Space))
                    Application.DoEvents()
                Loop
                Me.BPCLogoSound.Stop()
                Me.BPCLogoSound = Nothing
                waitTillDone = True
                performEffects = False
                bLoopSound = False
                y = 0
                x = 0
                dVolume = ""
                bCloseFirst = False
                DXSound.PlaySound(Me.directSoundSecondaryBuffer8_0, waitTillDone, performEffects, bLoopSound, y, x, dVolume, bCloseFirst)
                Do While (Me.directSoundSecondaryBuffer8_0.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                    Application.DoEvents()
                Loop
                Me.IntroSound.Run()
                Me.ClickSound = DXSound.LoadSound((DXSound.SoundPath & "\click.wav"))
                waitTillDone = True
                performEffects = True
                bLoopSound = False
                y = 0
                x = 0
                dVolume = ""
                bCloseFirst = False
                DXSound.PlaySound(Me.ClickSound, waitTillDone, performEffects, bLoopSound, y, x, dVolume, bCloseFirst)
                Me.LoadAllSounds()
                Dim prompt As String = String.Concat(New String() {"WELCOME! ", Addendums.AppTitle, " is written by Munawar Bijani; it has been ported to Windows by the work of Munawar Bijani and Ameer Armaly. Treasure Hunt version ", Me.AppVersion, ". ", Addendums.LegalCopyrights})
                Me.IStuff = 5
                Me.Treasure = ((Me.IStuff + 1))
                Me.Wall = ((Me.IStuff + 2))
                Me.Key = ((Me.IStuff + 3))
                Me.ControlPanel = ((Me.IStuff + 4))
                Me.challenger = ((Me.IStuff + 5))
                Me.RBomb = ((Me.IStuff + 6))
                Me.Water = ((Me.IStuff + 7))
                Me.Laser = ((Me.IStuff + 8))
                Me.Missile = ((Me.IStuff + 9))
                Me.RMissile = ((Me.IStuff + 10))
                Me.short_1 = ((Me.IStuff + 11))
                Me.Mine = ((Me.IStuff + 12))
                Me.MineControl = ((Me.IStuff + 13))
                Me.MineGuard = ((Me.IStuff + 14))
                Me.Reflector = ((Me.IStuff + 15))
                Me.Machine = ((Me.IStuff + &H10))
                Me.Mouse = ((Me.IStuff + &H11))
                Me.PassageMarker = ((Me.IStuff + &H12))
                Me.ClosedDoor = ((Me.IStuff + &H13))
                Me.OpenDoor = ((Me.IStuff + 20))
                Me.LockedDoor = ((Me.IStuff + &H15))
                Me.ChallWithKey = ((Me.IStuff + &H16))
                Me.JamesBrutus = ((Me.IStuff + &H17))
                Me.controler = ((Me.IStuff + &H18))
                Me.stuff = Strings.Split("nnothing.wav|nsnake.wav|nsword.wav|ncartrige.wav|nhealth.wav|nportal.wav|nvault.wav|nwall.wav|nchest.wav|npanel1.wav|nguard.wav|nbomb.wav|nwater.wav|nlaser.wav|nmissile.wav|nrmissile.wav|nglmissile.wav|nmine.wav|ncmine.wav|ngmine.wav|nreflector.wav|nmachine.wav|nmouse.wav|nnothing.wav|ncdoor.wav|nodoor.wav|ncldoor.wav|ngkey.wav|nbrutus.wav|ncontrol.wav", "|", -1, CompareMethod.Binary)
                'Me.Grid = New Short((Me.x + 1) - 1, (Me.y + 1) - 1) {}
                'Me.BGrid = New Short((Me.x + 1) - 1, (Me.y + 1) - 1) {}
                'Me.CGrid = New Single((Me.x + 1) - 1, (Me.y + 1) - 1) {}
                Me.ChallAmount = DefaultGuardCount
                Me.Weapons = New String(WeaponSlotCount - 1) {}
                Me.DetectRange = 1
                VBMath.Randomize()
                Me.ClickSound.Stop()
                waitTillDone = False
                Me.NLS((DXSound.string_0 & "\spaceenter.wav"), waitTillDone)
                waitForSpaceOrEnter()
                Me.IntroSound.Stop()
                Me.IntroSound = Nothing
                waitTillDone = False
                Me.MainMenu(waitTillDone)
                THConstVars.CannotDoKeydown = True
                Me.StopMusic()
                Me.MuteSounds()
                waitTillDone = False
                Me.NLS((DXSound.string_0 & "\intro.wav"), waitTillDone)
                Interaction.MsgBox(prompt, MsgBoxStyle.ApplicationModal, "Welcome!")
                Me.NNumber.Stop()
                If Not Me.IsFirstTimeLoading Then
                    modDirectShow.imediaControl_0 = modDirectShow.LoadMP3((DXSound.SoundPath & "\r18.mp3"))
                    modDirectShow.PlayMP3()
                    waitForSpaceOrEnter()
                    modDirectShow.StopMP3()
                    Me.IsFirstTimeLoading = True
                End If
                THConstVars.CannotDoKeydown = False
                Me.StartMusic()
                Me.UnmuteSounds()
                Me.HasDoneInit = True
            Catch err As Exception
                THConstVars.handleException(err, Timer1)
            End Try
        End Sub

        Private Sub learnGameSounds()
            Dim dVolume As String = ""
            Dim str3 As String = "menu_b1.wav|menu_b2.wav|menu_b3.wav|menu_b4.wav|menu_b5.wav|menu_b6.wav|menu_b7.wav|menu_b8.wav|menu_b9.wav|menu_b10.wav|menu_b11.wav|menu_b12.wav|menu_b13.wav|menu_return.wav "
            Dim choice As Integer = 0
            Dim waitTillDone As Boolean = False
            Dim performEffects As Boolean = False
            Dim bLoopSound As Boolean = False
            Dim y As Integer = 0
            Dim x As Integer = 0
            Dim bCloseFirst As Boolean = False
            While True
                choice = Me.GenerateMenu(dVolume, str3, choice - 1)
                Select Case choice
                    Case 1
                        waitTillDone = True
                        performEffects = False
                        bLoopSound = False
                        y = 0
                        x = 0
                        bCloseFirst = False
                        DXSound.PlaySound(Me.PickUpHealthSound, waitTillDone, performEffects, bLoopSound, y, x, str3, bCloseFirst)
                        Exit Select
                    Case 2
                        waitTillDone = True
                        performEffects = False
                        bLoopSound = False
                        y = 0
                        x = 0
                        bCloseFirst = False
                        DXSound.PlaySound(Me.TargetSound, waitTillDone, performEffects, bLoopSound, y, x, str3, bCloseFirst)
                        Exit Select
                    Case 3
                        y = 0
                        DXSound.smethod_1(Me.directSoundSecondaryBuffer8_3, True, False, Me.px, Me.py, y)
                        Exit Select
                    Case 4
                        waitTillDone = True
                        performEffects = False
                        bLoopSound = False
                        y = 0
                        x = 0
                        bCloseFirst = False
                        DXSound.PlaySound(Me.directSoundSecondaryBuffer8_4, waitTillDone, performEffects, bLoopSound, y, x, str3, bCloseFirst)
                        Exit Select
                    Case 5
                        y = 0
                        DXSound.smethod_1(Me.DoorSound(1), True, False, Me.px, Me.py, y)
                        Exit Select
                    Case 6
                        y = 0
                        DXSound.smethod_1(Me.PassageSound(1), True, False, Me.px, Me.py, y)
                        Exit Select
                    Case 7
                        waitTillDone = True
                        performEffects = False
                        bLoopSound = False
                        y = 0
                        x = 0
                        bCloseFirst = True
                        DXSound.PlaySound(DXSound.LoadSound((DXSound.SoundPath & "\launch.wav")), waitTillDone, performEffects, bLoopSound, y, x, str3, bCloseFirst)
                        Exit Select
                    Case 8
                        waitTillDone = True
                        performEffects = False
                        bLoopSound = False
                        y = 0
                        x = 0
                        bCloseFirst = True
                        DXSound.PlaySound(DXSound.LoadSound((DXSound.SoundPath & "\challgun.wav")), waitTillDone, performEffects, bLoopSound, y, x, str3, bCloseFirst)
                        Exit Select
                    Case 9
                        waitTillDone = True
                        performEffects = False
                        bLoopSound = False
                        y = 0
                        x = 0
                        bCloseFirst = True
                        DXSound.PlaySound(DXSound.LoadSound((DXSound.SoundPath & "\caught.wav")), waitTillDone, performEffects, bLoopSound, y, x, str3, bCloseFirst)
                        Exit Select
                    Case 10
                        waitTillDone = True
                        performEffects = False
                        bLoopSound = False
                        y = 0
                        x = 0
                        bCloseFirst = True
                        DXSound.PlaySound(DXSound.LoadSound((DXSound.SoundPath & "\redalert.wav")), waitTillDone, performEffects, bLoopSound, y, x, str3, bCloseFirst)
                        Exit Select
                    Case 11
                        waitTillDone = True
                        performEffects = False
                        bLoopSound = False
                        y = 0
                        x = 0
                        bCloseFirst = False
                        DXSound.PlaySound(Me.GetSound, waitTillDone, performEffects, bLoopSound, y, x, str3, bCloseFirst)
                        Exit Select
                    Case 12
                        waitTillDone = True
                        performEffects = False
                        bLoopSound = False
                        y = 0
                        x = 0
                        bCloseFirst = False
                        DXSound.PlaySound(Me.AccessDeniedSound, waitTillDone, performEffects, bLoopSound, y, x, str3, bCloseFirst)
                        Exit Select
                    Case 13
                        waitTillDone = True
                        performEffects = False
                        bLoopSound = False
                        y = 0
                        x = 0
                        bCloseFirst = False
                        DXSound.PlaySound(Me.EmptySound, waitTillDone, performEffects, bLoopSound, y, x, str3, bCloseFirst)
                        Exit Select
                    Case 14
                        Exit Sub
                End Select
            End While
        End Sub

        Private Sub MainMenu(ByRef Optional ResumeGame As Boolean = False)
            System.Diagnostics.Debug.WriteLine("In mainmenu")
            disableGameLoop()
            IsInMenu = True
            Dim str2 As String
            Dim num4 As Integer
            Dim str3 As String
            Me.MuteSounds()
            THConstVars.CannotDoKeydown = True
            Me.MenuSound = DXSound.LoadSound((DXSound.SoundPath & "\menus.wav"))
            Me.BackgroundSound.SetVolume(-10000)
            Me.DuelSound.SetVolume(-10000)
            If Me.IsFightingLast Then
                Me.FinalDuelSound.SetVolume(-10000)
            End If
            Me.MenuSound.SetVolume(0)
            Dim bCloseFirst As Boolean = True
            Dim bLoopSound As Boolean = True
            Dim performEffects As Boolean = False
            Dim x As Integer = 0
            Dim y As Integer = 0
            Dim dVolume As String = ""
            Dim waitTillDone As Boolean = False
            DXSound.PlaySound(Me.MenuSound, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
            If ResumeGame Then
                str2 = "menu_a1a.wav"
            Else
                str2 = "menu_a1.wav"
            End If
            str2 = (str2 & "|menu_a2.wav|menu_a6.wav|menu_a3.wav|menu_a4.wav")
            Do While True
                Dim num5 As Integer
                Dim num6 As Integer
                Dim num7 As Integer
                Dim num8 As Integer
                dVolume = "menu.wav"
                y = 0
                Select Case Me.GenerateMenu(dVolume, str2, y)
                    Case 1
                        Exit Do
                    Case 2
                        If Me.file_load_click() Then
                            ResumeGame = True
                            Exit Do
                        End If
                        Exit Select
                    Case 3
                        If Not ResumeGame Then ' Don't let them save a game that hasn't even started.
                            Exit Select
                        End If
                        If Me.file_save_click() Then
                            Exit Do
                        End If
                        Exit Select
                    Case 4
                        learnGameSounds()
                        Exit Select
                    Case 5
                        Me.ExitGame()
                        Exit Select
                End Select
            Loop
            If Not ResumeGame Then
                Dim num9 As Single
                Do While (num9 <> 1.0!)
                    str3 = "menu.wav"
                    dVolume = "menu_d1.wav|menu_d2.wav|menu_d4.wav|menu_d3.wav"
                    y = 0
                    THConstVars.Difficulty = Me.GenerateMenu(str3, dVolume, y)
                    Me.UnlimitedHealth = True
                    If Not Me.IsFull Then
                        If (THConstVars.Difficulty <> 4.0!) Then
                            num9 = 1.0!
                        Else
                            waitTillDone = True
                            performEffects = False
                            bLoopSound = False
                            y = 0
                            x = 0
                            str3 = ""
                            bCloseFirst = False
                            DXSound.PlaySound(Me.AccessDeniedSound, waitTillDone, performEffects, bLoopSound, y, x, str3, bCloseFirst)
                        End If
                    Else
                        num9 = 1.0!
                    End If
                    Application.DoEvents()
                Loop
                Me.InitGame()
            End If
            THConstVars.CannotDoKeydown = False
            Me.MenuSound.Stop()
            Me.MenuSound = Nothing
            Me.UnmuteSounds()
            Me.StartMusic()
            Me.BackgroundSound.SetVolume(Me.V)
            Me.DuelSound.SetVolume(Me.V)
            If Me.IsFightingLast Then
                Me.FinalDuelSound.SetVolume(Me.V)
            End If
            IsInMenu = False
            enableGameLoop()
        End Sub

        Private Sub method_0()
            Dim bCloseFirst As Boolean = True
            Dim bLoopSound As Boolean = False
            Dim performEffects As Boolean = False
            Dim x As Integer = 0
            Dim y As Integer = 0
            Dim dVolume As String = ""
            Dim waitTillDone As Boolean = False
            DXSound.PlaySound(Me.NNumber, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
        End Sub

        Private Sub AnnounceInvalidDirection()
            Me.NLS((DXSound.string_0 & "\ncannot.wav"), False)
            Me.NStop = True
        End Sub

        Private Function isBlocked(x As Integer, y As Integer) As Boolean
            If Not IsMapPosition(x, y) Then
                AnnounceInvalidDirection()
                Return True
            ElseIf Me.GetBlock(x, y) Then
                DXSound.PlaySound(Me.WallCrashSound, True, False, False, 0, 0, "", False)
                Return True
            End If
            Me.CGrid(x, y) = 1.0!
            Return False
        End Function

        Private Sub missileCommand(m As MissileAction)
            If keyDownDisabled() Then
                Exit Sub
            End If
            If Not IsDoingGMissile Then
                Exit Sub
            End If
            If movedInLastTick Then
                Exit Sub
            End If
            Dim g As Integer = GFront
            Dim s As Integer = GSpeed
            Select Case m
                Case MissileAction.turnRight
                    GFront = (GFront + 90) Mod 360
                    Exit Select
                Case MissileAction.turnLeft
                    GFront -= 90
                    If GFront < 0 Then GFront = 270
                    Exit Select
                Case MissileAction.speedUp
                    GSpeed += 1
                    If GSpeed > 10 Then GSpeed = 10
                    Exit Select
                Case MissileAction.slowDown
                    GSpeed -= 1
                    If GSpeed < 0 Then GSpeed = 0
            End Select
            If g <> GFront Then
                Dim dir As String = ""
                If GFront = 0 Then dir = "north"
                If GFront = 90 Then dir = "east"
                If GFront = 180 Then dir = "south"
                If GFront = 270 Then dir = "west"
                NStop = False
                Me.NLS((DXSound.string_0 & "\\n" & dir & ".wav"), False)
                NStop = True
            End If
            If s <> GSpeed Then
                Me.VoiceNumber(GSpeed)
            End If
        End Sub

        Private Sub swim(d As SwimDirection)
            If keyDownDisabled() Then
                Exit Sub
            End If
            If Not IsInWater Then
                Exit Sub
            End If
            Dim nextX As Integer = Me.px
            Dim nextY As Integer = Me.py
            Select Case d
                ' For up and down, we don't want rapid-fire. If we use canSwim here, we will get rapid-fire since
                ' the swimSound doesn't play
                Case SwimDirection.up
                    If movedInLastTick Then Exit Sub
                    DepthDecrease()
                    Exit Select
                Case SwimDirection.down
                    If movedInLastTick Then Exit Sub
                    DepthIncrease()
                    Exit Select
                Case SwimDirection.north
                    If WDepth = 0 Then Exit Sub
                    If Not canSwim(pressedActionButtonInLastTick) Then Exit Sub
                    nextY += 1
                    Exit Select
                Case SwimDirection.south
                    If WDepth = 0 Then Exit Sub
                    If Not canSwim(pressedActionButtonInLastTick) Then Exit Sub
                    nextY -= 1
                    Exit Select
                Case SwimDirection.east
                    ' For east and west, since these are done using arrow keys we change movedInLastTick instead of pressedActionButtonInLastTick
                    If WDepth = 0 Then Exit Sub
                    If Not canSwim(movedInLastTick) Then Exit Sub
                    nextX += 1
                    Exit Select
                Case SwimDirection.west
                    If WDepth = 0 Then Exit Sub
                    If Not canSwim(movedInLastTick) Then Exit Sub
                    nextX -= 1
                    Exit Select
            End Select
            If Not isBlocked(nextX, nextY) AndAlso (px <> nextX OrElse py <> nextY) Then
                px = nextX
                py = nextY
                DXSound.PlaySound(SwimSound, True, False, False, 0, 0, "", False)
            End If
            Determine()
            Me.DidNotSwim = 0
        End Sub

        Private Sub MovePlayer(w As WalkDirection)
            If keyDownDisabled() Then
                Exit Sub
            End If
            If IsInWater Or IsDoingGMissile Then
                Exit Sub
            End If
            If Not canTakeStep() Then
                Exit Sub
            End If
            Dim nextX As Integer = px
            Dim nextY As Integer = py
            Select Case w
                Case WalkDirection.north
                    If Not inMindOfGuard() Then
                        nextY += 1
                    Else
                        challs(WControl).ControlChall(chall.ControlAction.north)
                    End If
                    Exit Select
                Case WalkDirection.south
                    If Not inMindOfGuard() Then
                        nextY -= 1
                    Else
                        challs(WControl).ControlChall(chall.ControlAction.south)
                    End If
                    Exit Select
                Case WalkDirection.east
                    If Not inMindOfGuard() Then
                        nextX += 1
                    Else
                        challs(WControl).ControlChall(chall.ControlAction.east)
                    End If
                    Exit Select
                Case WalkDirection.west
                    If Not inMindOfGuard() Then
                        nextX -= 1
                    Else
                        challs(WControl).ControlChall(chall.ControlAction.west)
                    End If
                    Exit Select
            End Select
            ' The blocked-movement announcement pumps messages. Keep the live position valid while it plays.
            If isBlocked(nextX, nextY) Then Return
            If px <> nextX OrElse py <> nextY Then
                px = nextX
                py = nextY
                If (Me.whichFootstep = 0) Then
                    DXSound.PlaySound(Me.Footstep1Sound, True, False, False, 0, 0, "", False)
                Else
                    DXSound.PlaySound(Me.Footstep2Sound, True, False, False, 0, 0, "", False)
                End If
                Me.whichFootstep = (whichFootstep + 1) Mod maxFootsteps
                Determine()
            End If
        End Sub

        Public Sub MuteSounds()
            Me.WaterSound.SetVolume(-10000)
            Me.TargetSound.SetVolume(-10000)
            Me.MachineSound.SetVolume(-10000)
            Me.ReflectorSound.SetVolume(-10000)
            If (Not Me.BombAlarmSound Is Nothing) Then
                Me.BombAlarmSound.Stop()
            End If
            Dim num As Single = 1.0!
            Do
                Me.PassageSound(CInt(Math.Round(CDbl(num)))).Stop()
                Me.DoorSound(CInt(Math.Round(CDbl(num)))).Stop()
                num += 1
            Loop While (num <= 4.0!)
        End Sub

        Private Sub NLS(ByRef sFilename As String, ByRef Optional NWait As Boolean = False)
            Dim dsbufferdesc As DSBUFFERDESC
            Me.NNumber.Stop()
            THConstVars.MWait(10)
            dsbufferdesc.lFlags = CONST_DSBCAPSFLAGS.DSBCAPS_CTRLFREQUENCY
            Me.NNumber = DXSound.objDS.CreateSoundBufferFromFile(sFilename, dsbufferdesc)
            Me.NNumber.SetFrequency(Me.CurrentFreq)
            Me.method_0()

            If NWait Then
                Me.NumWait()
            End If
        End Sub

        Private Sub NumWait()
            Dim enteredWhilePressingKey As Boolean = DXInput.isKeyHeldDown()
            Do While (Me.NNumber.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                If enteredWhilePressingKey Then
                    enteredWhilePressingKey = DXInput.isKeyHeldDown()
                End If
                If Not enteredWhilePressingKey And DXInput.isKeyHeldDown() Then
                    Me.NStop = True
                    Exit Do
                End If
                Application.DoEvents()
            Loop
        End Sub

        Private Sub OMove_Tick()
            Me.SetC()
            Me.DoIfInWater(Stopwatch.GetTimestamp())
            Me.RemoteControlMissile()
            Me.EndReflector(Stopwatch.GetTimestamp())
            Me.TooCloseToMachine()
            ' A projectile can keep gameplay updates enabled during a key lock.
            ' Mission time still pauses during the locked transition.
            If THConstVars.CannotDoKeydown Then
                SuspendMissionCountdowns()
            Else
                Dim timestamp As Long = Stopwatch.GetTimestamp()
                Me.DoIfEscapingFromBomb(timestamp)
                Me.CountdownMachine(timestamp)
            End If
            Me.GenHealth(Stopwatch.GetTimestamp())
            Me.TSSRooms()
            Me.FindPassage(False)
            Me.EndControl(Stopwatch.GetTimestamp())
            Me.ProjectControl()
            Me.ProjectNeedle()
            Me.StartMusic()
        End Sub

        Private Sub OOCD(ByRef x As Integer, ByRef y As Integer)
            Dim num As Integer
            If (Me.BGrid(x, y) = Me.ClosedDoor) Then
                num = 0
                DXSound.smethod_1(Me.OpenDoorSound, True, False, x, y, num)
                Me.AllThingReplace(x, y, Me.OpenDoor)
            ElseIf (Me.BGrid(x, y) = Me.OpenDoor) Then
                num = 0
                DXSound.smethod_1(Me.CloseDoorSound, True, False, x, y, num)
                Me.AllThingReplace(x, y, Me.ClosedDoor)
                If ((x = Me.px) And (y = Me.py)) Then
                    num = 100
                    Dim challID As Integer = 0
                    Me.ReflectHit(num, challID)
                End If
            End If
        End Sub

        Private Sub OpenOrCloseDoor()
            If keyDownDisabled() Then
                Exit Sub
            End If
            If inMindOfGuard() Then
                challs(WControl).ControlChall(chall.ControlAction.openOrCloseDoor)
                Exit Sub
            End If
            Dim num As Integer
            Me.OOCD(Me.px, Me.py)
            If ((Me.px - 1) > 0) Then
                num = ((Me.px - 1))
                Me.OOCD(num, Me.py)
            End If
            If ((Me.px + 1) < Me.x) Then
                num = ((Me.px + 1))
                Me.OOCD(num, Me.py)
            End If
            If ((Me.py - 1) > 0) Then
                num = ((Me.py - 1))
                Me.OOCD(Me.px, num)
            End If
            If ((Me.py + 1) < Me.y) Then
                num = ((Me.py + 1))
                Me.OOCD(Me.px, num)
            End If
        End Sub

        Private Sub position()
            If keyDownDisabled() Then
                Exit Sub
            End If
            Dim str As String
            Dim gX As Integer
            Dim gY As Integer
            Dim flag As Boolean
            Me.NNumber.Stop()
            Me.NStop = False
            If Me.IsDoingGMissile Then
                gX = Me.GX
                gY = Me.GY
            Else
                gX = Me.px
                gY = Me.py
            End If
            If Me.IsDoingGMissile Then
                If Not Me.BlewUpMineControl Then
                    If (Me.MineY > gY) Then
                        str = "north"
                    End If
                    If (Me.MineY < gY) Then
                        str = "south"
                    End If
                    If (Me.MineX < gX) Then
                        str = (str & "West")
                    End If
                    If (Me.MineX > gX) Then
                        str = (str & "East")
                    End If
                    If (Not Me.NStop AndAlso (str <> "")) Then
                        flag = True
                        Me.NLS((DXSound.string_0 & "\npos1.wav"), flag)
                        If Not Me.NStop Then
                            flag = False
                            Me.NLS((DXSound.string_0 & "\n" & str & ".wav"), flag)
                            Me.NStop = True
                        End If
                    End If
                    Return
                End If
                If Not Me.HasBlownUpMachine Then
                    If (Me.MachineY > gY) Then
                        str = "north"
                    End If
                    If (Me.MachineY < gY) Then
                        str = "south"
                    End If
                    If (Me.MachineX < gX) Then
                        str = (str & "West")
                    End If
                    If (Me.MachineX > gX) Then
                        str = (str & "East")
                    End If
                    If (Not Me.NStop AndAlso (str <> "")) Then
                        flag = True
                        Me.NLS((DXSound.string_0 & "\npos5.wav"), flag)
                        If Not Me.NStop Then
                            flag = False
                            Me.NLS((DXSound.string_0 & "\n" & str & ".wav"), flag)
                            Me.NStop = True
                        End If
                    End If
                    Return
                End If
            End If
            If (Me.WinY > gY) Then
                str = "north"
            End If
            If (Me.WinY < gY) Then
                str = "south"
            End If
            If (Me.WinX < gX) Then
                str = (str & "West")
            End If
            If (Me.WinX > gX) Then
                str = (str & "East")
            End If
            If Not Me.NStop Then
                If (str <> "") Then
                    flag = True
                    Me.NLS((DXSound.string_0 & "\npos2.wav"), flag)
                    If Me.NStop Then
                        Return
                    End If
                    flag = True
                    Me.NLS((DXSound.string_0 & "\n" & str & ".wav"), flag)
                End If
                str = ""
                If Not Me.NStop Then
                    If Not Me.HasKey Then
                        If (Me.KeyY > gY) Then
                            str = "north"
                        End If
                        If (Me.KeyY < gY) Then
                            str = "south"
                        End If
                        If (Me.KeyX < gX) Then
                            str = (str & "West")
                        End If
                        If (Me.KeyX > gX) Then
                            str = (str & "East")
                        End If
                        If Me.NStop Then
                            Return
                        End If
                        If (str <> "") Then
                            flag = True
                            Me.NLS((DXSound.string_0 & "\npos3.wav"), flag)
                            If Me.NStop Then
                                Return
                            End If
                            flag = True
                            Me.NLS((DXSound.string_0 & "\n" & str & ".wav"), flag)
                            If Me.NStop Then
                                Return
                            End If
                        End If
                    End If
                    str = ""
                    If (Me.PanelY > gY) Then
                        str = "north"
                    End If
                    If (Me.PanelY < gY) Then
                        str = "south"
                    End If
                    If (Me.PanelX < gX) Then
                        str = (str & "West")
                    End If
                    If (Me.PanelX > gX) Then
                        str = (str & "East")
                    End If
                    If Not Me.NStop Then
                        If (str <> "") Then
                            flag = True
                            Me.NLS((DXSound.string_0 & "\npos4.wav"), flag)
                            If Me.NStop Then
                                Return
                            End If
                            flag = True
                            Me.NLS((DXSound.string_0 & "\n" & str & ".wav"), flag)
                        End If
                        If Not Me.NStop Then
                            str = ""
                            If (180 > gY) Then
                                str = "north"
                            End If
                            If (180 < gY) Then
                                str = "south"
                            End If
                            If (&H2E < gX) Then
                                str = (str & "West")
                            End If
                            If (&H2E > gX) Then
                                str = (str & "East")
                            End If
                            If Not Me.NStop Then
                                If (str <> "") Then
                                    flag = True
                                    Me.NLS((DXSound.string_0 & "\npos6.wav"), flag)
                                    If Me.NStop Then
                                        Return
                                    End If
                                    flag = True
                                    Me.NLS((DXSound.string_0 & "\n" & str & ".wav"), flag)
                                End If
                                Me.NStop = True
                            End If
                        End If
                    End If
                End If
            End If
        End Sub

        Private Sub ProjectControl()
            If Me.IsLaunchingControl Then
                If (controlLaunchTracker * frameTime >= 200) Then
                    controlLaunchTracker = 0
                    If (((Me.py + Me.DisControl)) > Me.y) Then
                        THConstVars.CannotDoKeydown = False
                        Me.IsLaunchingControl = False
                    Else
                        Dim cY As Integer = ((Me.py + Me.DisControl))
                        If Me.GetBlock(Me.px, cY) Then
                            THConstVars.CannotDoKeydown = False
                            Me.IsLaunchingControl = False
                        ElseIf (Me.DisControl > 20) Then
                            THConstVars.CannotDoKeydown = False
                            Me.IsLaunchingControl = False
                        Else
                            Dim target As chall = Nothing
                            If Me.IsChall(Me.px, cY) Then
                                target = CurrentOpponentPositions().Find(Me.px, cY, Me.WControl, includeMissionOpponents:=False)
                            End If
                            If target IsNot Nothing Then
                                target.GetReadyForControl()
                                Me.WControl = target.OpponentSlot
                                ResetMindControlTiming()
                                Me.SControl = 0
                                Me.IsLaunchingControl = False
                                Me.IsControling = True
                                Me.ControlLaunchSound.Stop()
                                DXSound.PlaySound(Me.ControlHitSound, True, False)
                                THConstVars.CannotDoKeydown = False
                            Else
                                Me.DisControl = ((Me.DisControl + 1))
                            End If
                        End If
                    End If
                Else
                    controlLaunchTracker += 1
                End If
            End If
        End Sub

        Private Function FindNeedleTarget(column As Integer, row As Integer) As chall
            If Not Me.IsChall(column, row) OrElse Me.challs Is Nothing Then Return Nothing

            For index As Integer = 1 To Math.Min(Me.ChallAmount, Me.challs.GetUpperBound(0))
                Dim guard As chall = Me.challs(index)
                If guard IsNot Nothing AndAlso guard.A > 0 AndAlso Not guard.IsDeadValid AndAlso
                    guard.x = column AndAlso guard.y = row Then
                    Return guard
                End If
            Next
            Return Nothing
        End Function

        Private Sub ProjectNeedle()
            If Me.IsLaunchingNeedle Then
                If (needleTracker * frameTime >= 100) Then
                    needleTracker = 0
                    If (Me.DisNeedle > 10) Then
                        Me.IsLaunchingNeedle = False
                        THConstVars.CannotDoKeydown = False
                    Else
                        Dim cY As Integer = ((Me.py + Me.DisNeedle))
                        If Me.GetBlock(Me.px, cY) Then
                            THConstVars.CannotDoKeydown = False
                            Me.IsLaunchingNeedle = False
                            Me.NeedleLaunchSound.Stop()
                        Else
                            Dim guard As chall = FindNeedleTarget(Me.px, cY)
                            If guard IsNot Nothing Then
                                Me.IsLaunchingNeedle = False
                                Me.NeedleLaunchSound.Stop()
                                Dim bCloseFirst As Boolean = True
                                Dim bLoopSound As Boolean = False
                                Dim performEffects As Boolean = False
                                Dim soundX As Integer = 0
                                Dim y As Integer = 0
                                Dim dVolume As String = ""
                                Dim waitTillDone As Boolean = False
                                DXSound.PlaySound(Me.NeedleHitSound, bCloseFirst, bLoopSound, performEffects, soundX, y, dVolume, waitTillDone)
                                guard.IsPoisoned = True
                                If Not guard.IsMaster Then
                                    guard.NumOfNeedles += 1
                                Else
                                    guard.NumOfNeedles = 1
                                End If
                                y = 5
                                Me.HarmChall(y, Me.px, cY)
                                THConstVars.CannotDoKeydown = False
                            Else
                                Me.DisNeedle = ((Me.DisNeedle + 1))
                            End If
                        End If
                    End If
                Else
                    needleTracker += 1
                End If
            End If
        End Sub

        Public Sub ReflectHit(ByRef amount As Integer, ByRef Optional ChallID As Integer = 0)
            Dim num2 As Integer
            Dim flag4 As Boolean
            If Me.DoingReflector Then
                Dim bCloseFirst As Boolean = True
                Dim bLoopSound As Boolean = False
                Dim performEffects As Boolean = False
                Dim x As Integer = 0
                num2 = 0
                Dim dVolume As String = ""
                flag4 = False
                DXSound.PlaySound(Me.ShieldSound, bCloseFirst, bLoopSound, performEffects, x, num2, dVolume, flag4)
            Else
                Me.SubHealth(amount)
                If Me.h > 0 Then
                    num2 = 0
                    DXSound.smethod_1(Me.CharHitSound, True, False, Me.px, Me.py, num2)
                End If
            End If
        End Sub

        Private Sub reg()
            Me.EnableInFull()
        End Sub

        Private Sub SuspendElapsedTiming()
            SuspendMissileTiming()
            SuspendMissionCountdowns()
            reflectorLastTimestamp = Nothing
            supplyRestockLastTimestamp = Nothing
            mindControlLastTimestamp = Nothing
            waterLastTimestamp = Nothing
        End Sub

        Private Sub SuspendMissionCountdowns()
            machineCountdown.Suspend()
            escapeCountdown.Suspend()
        End Sub

        Private Structure MissionCountdownClock
            Private lastTimestamp As Long?
            Private elapsedTicks As Long
            Private Const StallMilliseconds As Integer = 250

            Public Sub Suspend()
                lastTimestamp = Nothing
            End Sub

            Public Function SecondIsDue(timestamp As Long) As Boolean
                If lastTimestamp.HasValue Then
                    Dim elapsed As Long = timestamp - lastTimestamp.Value
                    ' Carry ordinary jitter. Exclude long unclassified stalls to avoid rushed cues.
                    If elapsed >= 0 AndAlso elapsed <= Stopwatch.Frequency * StallMilliseconds \ 1000 Then
                        elapsedTicks += elapsed
                    End If
                End If
                lastTimestamp = timestamp
                If elapsedTicks < Stopwatch.Frequency Then Return False

                elapsedTicks -= Stopwatch.Frequency
                Return True
            End Function
        End Structure

        Private Sub SuspendMissileTiming()
            missileLastTimestamp = -1
        End Sub

        Private Function MissileStepIsDue(timestamp As Long) As Boolean
            If missileLastTimestamp >= 0 Then
                Dim elapsed As Long = timestamp - missileLastTimestamp
                ' Treat a long gap as suspended play rather than making up missed movement.
                If elapsed >= 0 AndAlso elapsed <= Stopwatch.Frequency * MaxMissileSampleMilliseconds \ 1000 Then
                    missileElapsedTicks += elapsed
                End If
            End If
            missileLastTimestamp = timestamp
            If missileElapsedTicks < CLng(GSpeed) * Stopwatch.Frequency Then Return False

            ' Start the next delay at this step. Never bank overdue steps.
            missileElapsedTicks = 0
            Return True
        End Function

        Private Sub RemoteControlMissile()
            If Me.IsDoingGMissile Then
                If MissileStepIsDue(Stopwatch.GetTimestamp()) Then
                    Me.Grid(Me.GX, Me.GY) = Me.BGrid(Me.GX, Me.GY)
                    If (Me.GFront = 0) Then
                        Me.GY = ((Me.GY + 1))
                    End If
                    If (Me.GFront = 90) Then
                        Me.GX = ((Me.GX + 1))
                    End If
                    If (Me.GFront = 180) Then
                        Me.GY = ((Me.GY - 1))
                    End If
                    If (Me.GFront = 270) Then
                        Me.GX = ((Me.GX - 1))
                    End If
                    If ((((Me.GX < 1) Or (Me.GX > Me.x)) Or (Me.GY < 1)) Or (Me.GY > Me.y)) Then
                        Me.IsDoingGMissile = False
                    ElseIf (((Me.Grid(Me.GX, Me.GY) = Me.Wall) Or (Me.Grid(Me.GX, Me.GY) = Me.ClosedDoor)) Or (Me.Grid(Me.GX, Me.GY) = Me.LockedDoor)) Then
                        Me.IsDoingGMissile = False
                        Me.GExplodeMissile()
                    Else
                        Dim z As Integer = 0
                        DXSound.smethod_1(Me.directSoundSecondaryBuffer8_3, True, False, Me.GX, Me.GY, z)
                        If (Me.Grid(Me.GX, Me.GY) = Me.MineGuard) Then
                            Me.GExplodeMissile()
                        Else
                            Dim str As String
                            Dim flag As Boolean
                            ' Temporary occupants can hide the control centre in Grid.
                            If Not Me.BlewUpMineControl AndAlso Me.BGrid(Me.GX, Me.GY) = Me.MineControl Then
                                Me.GExplodeMissile()
                                Me.BlewUpMineControl = True
                                Me.Grid(Me.GX, Me.GY) = Me.Water
                                Me.BGrid(Me.GX, Me.GY) = Me.Water
                                Dim x As Integer = Me.x
                                Dim i As Integer = 1
                                Do While (i <= x)
                                    Dim num4 As Integer = (Math.Round(Conversion.Int(CDbl((CDbl(Me.y) / 2)))))
                                    Dim j As Integer = 1
                                    Do While (j <= num4)
                                        If (((Me.BGrid(i, j) = Me.Mine) Or (Me.BGrid(i, j) = Me.MineGuard)) Or (Me.BGrid(i, j) = Me.MineControl)) Then
                                            Me.Grid(i, j) = Me.Water
                                            Me.BGrid(i, j) = Me.Water
                                        End If
                                        Application.DoEvents()
                                        j = ((j + 1))
                                    Loop
                                    i = ((i + 1))
                                Loop
                                str = "r4.wav"
                                flag = False
                                DXSound.Radio(str, flag)
                            ElseIf ((Me.Grid(Me.GX, Me.GY) = Me.Machine) Or (Me.BGrid(Me.GX, Me.GY) = Me.Machine)) Then
                                Me.GExplodeMissile()
                            Else
                                Me.Grid(Me.GX, Me.GY) = Me.short_1
                                flag = True
                                Dim bLoopSound As Boolean = False
                                Dim performEffects As Boolean = False
                                z = 0
                                Dim y As Integer = 0
                                str = ""
                                Dim waitTillDone As Boolean = False
                                DXSound.PlaySound(Me.directSoundSecondaryBuffer8_4, flag, bLoopSound, performEffects, z, y, str, waitTillDone)
                            End If
                        End If
                    End If
                End If
            End If
        End Sub

        Private Sub ReportAmunition(ByRef Optional DNStop As Boolean = False)
            If keyDownDisabled() Then
                Exit Sub
            End If
            Me.NStop = False
            Me.NNumber.Stop()

            If Me.UnlimitedBullets Then
                Dim nWait As Boolean = False
                Me.NLS((DXSound.string_0 & "\nunlimited.wav"), nWait)
            Else
                Select Case Strings.LCase(Me.Weapons(Me.WPos))
                    Case "gun"
                        Me.VoiceNumber(Bullets)
                        Exit Select
                    Case "sword"
                        Me.VoiceNumber(Swrd)
                        Exit Select
                    Case "bombs"
                        Me.VoiceNumber(bombs)
                        Exit Select
                    Case "laser"
                        Me.VoiceNumber(ALaser)
                        Exit Select
                    Case "gmissile"
                        Me.VoiceNumber(short_2)
                        Exit Select
                    Case "reflector"
                        Me.VoiceNumber(short_3)
                        Exit Select
                    Case "control"
                        Me.VoiceNumber(AControl)
                        Exit Select
                End Select
            End If
            If Not DNStop Then
                Me.NStop = True
            End If
        End Sub

        Private Sub ReturnToStartingPoint()
            If keyDownDisabled() Then
                Exit Sub
            End If
            If Not Me.IsFightingLast Then
                THConstVars.CannotDoKeydown = True
                Dim bCloseFirst As Boolean = True
                Dim bLoopSound As Boolean = False
                Dim performEffects As Boolean = False
                Dim x As Integer = 0
                Dim y As Integer = 0
                Dim dVolume As String = ""
                Dim waitTillDone As Boolean = False
                DXSound.PlaySound(Me.TeleportSound, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
                Do While (Me.TeleportSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                    Application.DoEvents()
                Loop
                Me.px = 2
                Me.py = &H67
                THConstVars.CannotDoKeydown = False
            End If
        End Sub

        Private Sub SayHasVisited()
            If keyDownDisabled() Then
                Exit Sub
            End If
            Dim flag As Boolean
            Me.NStop = True
            If (Me.CGrid(Me.px, Me.py) = 1.0!) Then
                flag = False
                Me.NLS((DXSound.string_0 & "\nyes.wav"), flag)
            Else
                flag = False
                Me.NLS((DXSound.string_0 & "\nno.wav"), flag)
            End If
        End Sub

        Private Sub SayInventory()
            If keyDownDisabled() Then
                Exit Sub
            End If
            Me.NNumber.Stop()
            Me.NStop = False
            Dim nWait As Boolean = True
            Me.NLS((DXSound.string_0 & "\i.wav"), nWait)
            If Not Me.NStop Then
                Dim flag As Boolean
                If Me.HasKey Then
                    nWait = True
                    Me.NLS((DXSound.string_0 & "\i1.wav"), nWait)
                    flag = True
                End If
                If Not Me.NStop Then
                    If Me.HasMainKey Then
                        nWait = True
                        Me.NLS((DXSound.string_0 & "\i2.wav"), nWait)
                        flag = True
                    End If
                    If Not Me.NStop Then
                        If Me.HasShutDownCard Then
                            nWait = True
                            Me.NLS((DXSound.string_0 & "\i3.wav"), nWait)
                            flag = True
                        End If
                        If Not flag Then
                            nWait = False
                            Me.NLS((DXSound.string_0 & "\nnothing.wav"), nWait)
                        End If
                        Me.NStop = True
                    End If
                End If
            End If
        End Sub

        Private Sub SayLocation()
            If keyDownDisabled() Then
                Exit Sub
            End If
            Me.NNumber.Stop()
            Me.NStop = False
            Dim px As Long = Me.px
            Me.VoiceNumber(px)
            Me.px = (px)
            If Not Me.NStop Then
                Me.NumWait()

                If Not Me.NStop Then
                    px = Me.py
                    Me.VoiceNumber(px)
                    Me.py = (px)
                    Me.NStop = True
                End If
            End If
        End Sub

        Private Function ScanForItem(ByRef Range As Integer, ByRef thing As Integer, ByRef Optional replaceIt As Integer = 0) As Boolean
            Dim flag As Boolean
            Dim flag2 As Boolean
            Dim flag3 As Boolean
            Dim num2 As Integer = Range
            Dim i As Integer = 0
            Do While (i <= num2)
                If ((((((Me.px - i)) >= 1) And (((Me.px + i)) <= Me.x)) And (((Me.py + i)) <= Me.y)) And (((Me.py - i)) >= 1)) Then
                    If (Me.Grid(((Me.px + i)), Me.py) = thing) Then
                        flag = True
                        If (Not replaceIt = 0) Then
                            Me.Grid(((Me.px + i)), Me.py) = replaceIt
                        End If
                    End If
                    If (Me.Grid(Me.px, ((Me.py + i))) = thing) Then
                        flag2 = True
                        If (Not replaceIt = 0) Then
                            Me.Grid(Me.px, ((Me.py + i))) = replaceIt
                        End If
                    End If
                    If (Me.Grid(((Me.px - i)), Me.py) = thing) Then
                        flag = True
                        If (Not replaceIt = 0) Then
                            Me.Grid(((Me.px - i)), Me.py) = replaceIt
                        End If
                    End If
                    If (Me.Grid(Me.px, ((Me.py - i))) = thing) Then
                        flag2 = True
                        If (Not replaceIt = 0) Then
                            Me.Grid(Me.px, ((Me.py - i))) = replaceIt
                        End If
                    End If
                End If
                i = ((i + 1))
            Loop
            If (flag And flag2) Then
                flag3 = True
            End If
            Return flag3
        End Function

        Private Sub SetC()
            Dim num As Integer
            If Me.IsControling Then
                num = 0
                DXSound.SetCoordinates(Me.challs(CInt(Me.WControl)).x, Me.challs(CInt(Me.WControl)).y, num)
            Else
                num = 0
                DXSound.SetCoordinates(Me.px, Me.py, num)
            End If
            Me.CharHitSound.GetDirectSound3DBuffer.SetPosition(CSng(Me.px), CSng(Me.py), 0!, CONST_DS3DAPPLYFLAGS.DS3D_IMMEDIATE)
        End Sub

        Private Sub SetChalls()
            Me.challs = New chall((Me.ChallAmount + 1) - 1) {}
            Dim challAmount As Integer = Me.ChallAmount
            Dim i As Integer = 1
            Do While (i <= challAmount)
                Dim flag As Boolean
                Me.challs(i) = New chall
                Do While Not flag
                    Dim px As Integer = (Math.Round(CDbl((1.0! + Conversion.Int(CSng((Me.x * VBMath.Rnd)))))))
                    Dim py As Integer = (Math.Round(CDbl((1.0! + Conversion.Int(CSng((Me.y * VBMath.Rnd)))))))
                    If ((((px < 3) Or (px > (Me.x - 2))) Or (py < 3)) Or (py > (Me.y - 2))) Then
                        flag = False
                    Else
                        Dim num4 As Integer = Me.BGrid(px, py)
                        If (((((((num4 <> Me.ClosedDoor) And (num4 <> Me.OpenDoor)) And (num4 <> Me.LockedDoor)) And (num4 <> Me.Water)) And (num4 <> Me.Wall)) And (num4 <> Me.Mine)) And (num4 <> Me.MineGuard)) Then
                            flag = True
                            Dim cHealth As Integer = 50
                            Dim s As Integer = (Math.Round(CDbl((1.0! + Conversion.Int(CSng((2.0! * VBMath.Rnd)))))))
                            Dim t As Integer = (Math.Round(CDbl((1.0! + Conversion.Int(CSng((3.0! * VBMath.Rnd)))))))
                            Dim dead As Boolean = False
                            Me.challs(i).init(px, py, i, cHealth, s, t, dead)
                        End If
                    End If
                Loop
                flag = False
                Application.DoEvents()
                i = ((i + 1))
            Loop
        End Sub

        Private Sub SetWeapon(ByRef WName As String, ByRef Optional pos As Integer = 0)
            If (pos = 0) Then
                Dim num As Integer
                Do While (Me.Weapons(num) <> "")
                    num = ((num + 1))
                    If (Me.Weapons(num) = WName) Then
                        Return
                    End If
                Loop
                Me.Weapons(num) = WName
            Else
                Me.Weapons(pos) = WName
            End If
        End Sub

        Private Sub shoot()
            Dim flag As Boolean
            Dim flag2 As Boolean
            Dim flag3 As Boolean
            Dim num2 As Integer
            Dim num3 As Integer
            Dim str As String
            Dim flag4 As Boolean
            If (Me.Bullets <= 0) Then
                flag = True
                flag2 = False
                flag3 = False
                num2 = 0
                num3 = 0
                str = ""
                flag4 = False
                DXSound.PlaySound(Me.EmptySound, flag, flag2, flag3, num2, num3, str, flag4)
            Else
                flag4 = True
                flag3 = False
                flag2 = False
                num3 = 0
                num2 = 0
                str = ""
                flag = False
                DXSound.PlaySound(Me.GunSound, flag4, flag3, flag2, num3, num2, str, flag)
                If Not Me.UnlimitedBullets Then
                    Me.Bullets = ((Me.Bullets - 1))
                End If
                If CurrentOpponentPositions().Find(Me.px, Me.py, Me.WControl) IsNot Nothing Then
                    Dim amount As Integer = (Math.Round(CDbl((11.0! + Conversion.Int(CSng((5.0! * VBMath.Rnd)))))))
                    HitOpponentsOnSquare(amount, Me.px, Me.py)
                End If
            End If
        End Sub

        Private Sub ShootLaser()
            Dim flag As Boolean
            Dim flag2 As Boolean
            Dim flag3 As Boolean
            Dim num2 As Integer
            Dim num3 As Integer
            Dim str As String
            Dim flag4 As Boolean
            If (Me.ALaser <= 0) Then
                flag = True
                flag2 = False
                flag3 = False
                num2 = 0
                num3 = 0
                str = ""
                flag4 = False
                DXSound.PlaySound(Me.EmptySound, flag, flag2, flag3, num2, num3, str, flag4)
            Else
                flag4 = True
                flag3 = False
                flag2 = False
                num3 = 0
                num2 = 0
                str = ""
                flag = False
                DXSound.PlaySound(Me.LaserGunSound, flag4, flag3, flag2, num3, num2, str, flag)
                If Not Me.UnlimitedBullets Then
                    Me.ALaser = ((Me.ALaser - 1))
                End If
                If CurrentOpponentPositions().Find(Me.px, Me.py, Me.WControl) IsNot Nothing Then
                    Dim amount As Integer = (Math.Round(CDbl((11.0! + Conversion.Int(CSng((100.0! * VBMath.Rnd)))))))
                    HitOpponentsOnSquare(amount, Me.px, Me.py)
                End If
            End If
        End Sub

        Public Sub ShutDown()
            THConstVars.IsShuttingDown = True
            If Me.HasDoneInit Then
                Dim challAmount As Integer = Me.ChallAmount
                Dim i As Integer = 1
                Do While (i <= challAmount)
                    Me.challs(i) = Nothing
                    i = ((i + 1))
                Loop
                DXSound.directSound3DListener8_0 = Nothing
                DXSound.objDS = Nothing
                DXSound.objDX = Nothing
            End If
            Information.Err.Clear()
            ProjectData.EndApp()
        End Sub

        Private Sub snake()
            If (Me.Swrd > 0) Then
                If Not Me.UnlimitedBullets Then
                    Me.Swrd = ((Me.Swrd - 1))
                End If
                Me.Grid(Me.px, Me.py) = 1
            Else
                Dim num As Integer = (Math.Round(CDbl((1.0! + Conversion.Int(CSng((2.0! * VBMath.Rnd)))))))
                If (num = 2) Then
                    Dim amount As Integer = 5
                    Dim challID As Integer = 0
                    Me.ReflectHit(amount, challID)
                End If
            End If
        End Sub

        Public Sub StartMusic()
            Dim flag As Boolean
            Dim flag2 As Boolean
            Dim flag3 As Boolean
            Dim num As Integer
            Dim num2 As Integer
            Dim str As String
            Dim flag4 As Boolean
            If ((Me.NumAlert > 0) And Not Me.IsFightingLast) Then
                If (Me.DuelSound.GetStatus <> CONST_DSBSTATUSFLAGS.DSBSTATUS_LOOPING) Then
                    Me.DuelSound.SetVolume(Me.V)
                    If (Me.CaughtSound.GetStatus <> CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING) Then
                        flag = False
                        flag2 = True
                        flag3 = False
                        num = 0
                        num2 = 0
                        str = ""
                        flag4 = False
                        DXSound.PlaySound(Me.DuelSound, flag, flag2, flag3, num, num2, str, flag4)
                    End If
                End If
            Else
                Dim duelSound As DirectSoundSecondaryBuffer8 = Me.DuelSound
                duelSound.Stop()
                duelSound.SetCurrentPosition(0)
                duelSound = Nothing
            End If
            If ((Me.NumAlert = 0) And Not Me.IsFightingLast) Then
                If (Me.BackgroundSound.GetStatus <> CONST_DSBSTATUSFLAGS.DSBSTATUS_LOOPING) Then
                    Me.BackgroundSound.SetVolume(Me.V)
                    flag4 = False
                    flag3 = True
                    flag2 = False
                    num2 = 0
                    num = 0
                    str = ""
                    flag = False
                    DXSound.PlaySound(Me.BackgroundSound, flag4, flag3, flag2, num2, num, str, flag)
                End If
            ElseIf (Me.CaughtSound.GetStatus <> CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING) Then
                Dim backgroundSound As DirectSoundSecondaryBuffer8 = Me.BackgroundSound
                backgroundSound.Stop()
                backgroundSound.SetCurrentPosition(0)
                backgroundSound = Nothing
            End If
            If Me.IsFightingLast Then
                Me.BackgroundSound.Stop()
                Me.DuelSound.Stop()
                Me.BackgroundSound.SetCurrentPosition(0)
                Me.DuelSound.SetCurrentPosition(0)
                If (Me.FinalDuelSound Is Nothing) Then
                    Me.FinalDuelSound = DXSound.LoadSound((DXSound.SoundPath & "\finalfight.wav"))
                End If
                If (Me.FinalDuelSound.GetStatus <> CONST_DSBSTATUSFLAGS.DSBSTATUS_LOOPING) Then
                    Me.FinalDuelSound.SetVolume(Me.V)
                    flag4 = False
                    flag3 = True
                    flag2 = False
                    num2 = 0
                    num = 0
                    str = ""
                    flag = False
                    DXSound.PlaySound(Me.FinalDuelSound, flag4, flag3, flag2, num2, num, str, flag)
                End If
            ElseIf (Not Me.FinalDuelSound Is Nothing) Then
                Me.FinalDuelSound.Stop()
                Me.FinalDuelSound = Nothing
            End If
        End Sub

        Private Sub updateFrame()
            ' Audio and dialogs can pump messages while gameplay is already on the stack.
            If gameplayFrameActive Then Return

            gameplayFrameActive = True
            Try
                System.Diagnostics.Debug.WriteLine("timer: before performaction")
                performActions()
                System.Diagnostics.Debug.WriteLine("timer: after performaction")
                Dim updateTargetCue As Boolean = Not ((THConstVars.CannotDoKeydown And Not Me.IsLaunchingControl) And
                                                       Not Me.IsLaunchingNeedle) AndAlso Not Me.IsInPauseState
                If updateTargetCue Then
                    System.Diagnostics.Debug.WriteLine("timer: ok to execute oMove_tick")
                    Me.OMove_Tick()
                Else
                    SuspendElapsedTiming()
                End If
                frameTracker += 1
                Select Case THConstVars.Difficulty
                    Case 1.0!
                        If (frameTracker >= 100) Then
                            frameTracker = 0
                            Me.EMove_Tick()
                        End If
                        Exit Select
                    Case 2.0!
                        If (frameTracker >= 60) Then
                            frameTracker = 0
                            Me.EMove_Tick()
                        End If
                        Exit Select
                    Case 3.0!
                        If (frameTracker >= 40) Then
                            frameTracker = 0
                            Me.EMove_Tick()
                        End If
                        Exit Select
                    Case 4.0!
                        If (frameTracker >= 10) Then
                            frameTracker = 0
                            EMove_Tick()
                        End If
                        Exit Select
                End Select
                If updateTargetCue Then Me.TargetBeep()
                Me.CharDied(False) ' If char is dead, will play lose sound. Also responsible for low health notification
            Catch e As Exception
                THConstVars.handleException(e, Timer1)
            Finally
                gameplayFrameActive = False
            End Try
        End Sub

        Private Sub Stats()
            If keyDownDisabled() Then
                Exit Sub
            End If
            Me.NNumber.Stop()
            Me.NStop = False
            Dim nWait As Boolean = True
            Me.NLS((DXSound.string_0 & "\nstatus1.wav"), nWait)
            If Not Me.NStop Then
                Dim h As Long
                If Me.UnlimitedHealth Then
                    nWait = True
                    Me.NLS((DXSound.string_0 & "\nunlimited.wav"), nWait)
                    If Me.NStop Then
                        Return
                    End If
                Else
                    h = Me.h
                    Me.VoiceNumber(h)
                    Me.h = (h)
                    If Me.NStop Then
                        Return
                    End If
                End If
                nWait = True
                Me.NLS((DXSound.string_0 & "\nstatus2.wav"), nWait)
                If Not Me.NStop Then
                    h = Me.Points
                    Me.VoiceNumber(h)
                    Me.Points = CInt(h)
                    Me.NumWait()

                    If Not Me.NStop Then
                        nWait = True
                        Me.NLS((DXSound.string_0 & "\nstatus3.wav"), nWait)
                        Me.NumWait()

                        If Not Me.NStop Then
                            nWait = True
                            Me.ReportAmunition(nWait)
                            Me.NumWait()

                            If Not Me.NStop Then
                                nWait = True
                                Me.NLS((DXSound.string_0 & "\nstatus4.wav"), nWait)
                                If Not Me.NStop Then
                                    nWait = True
                                    Me.NLS((DXSound.string_0 & "\nstatus5.wav"), nWait)
                                    If Not Me.NStop Then
                                        h = Me.ch
                                        Me.VoiceNumber(h)
                                        Me.ch = CInt(h)
                                        Me.NumWait()

                                        If Not Me.NStop Then
                                            If (Me.ch = 1) Then
                                                nWait = True
                                                Me.NLS((DXSound.string_0 & "\nstatus6.wav"), nWait)
                                            Else
                                                nWait = True
                                                Me.NLS((DXSound.string_0 & "\nstatus6s.wav"), nWait)
                                            End If
                                            If Not Me.NStop Then
                                                Me.position()
                                            End If
                                        End If
                                    End If
                                End If
                            End If
                        End If
                    End If
                End If
            End If
        End Sub

        Private Sub StopMusic()
            Me.DuelSound.Stop()
            Me.BackgroundSound.Stop()

            If Me.IsFightingLast Then
                Me.FinalDuelSound.Stop()
            End If
        End Sub

        Private Sub StopTimer()
        End Sub

        Public Sub SubHealth(ByRef ASub As Integer)
            If Not Me.UnlimitedHealth Then
                Me.h = ((Me.h - ASub))
            End If
        End Sub

        Private Sub SwingSword()
            If (Me.Swrd > 0) Then
                Dim bCloseFirst As Boolean = True
                Dim bLoopSound As Boolean = False
                Dim performEffects As Boolean = False
                Dim x As Integer = 0
                Dim y As Integer = 0
                Dim dVolume As String = ""
                Dim waitTillDone As Boolean = False
                DXSound.PlaySound(Me.SwingSwordSound, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
                If CurrentOpponentPositions().Find(Me.px, Me.py, Me.WControl) IsNot Nothing Then
                    Dim num2 As Integer = (Math.Round(CDbl(VBMath.Rnd)))
                    If (num2 <= Me.Accuracy) Then
                        Me.Accuracy = (Math.Round(CDbl((Me.Accuracy + ((11.0! + Conversion.Int(CSng((10.0! * VBMath.Rnd)))) / 1000.0!)))))
                        Dim amount As Integer = (Math.Round(CDbl(((11.0! + Conversion.Int(CSng((10.0! * VBMath.Rnd)))) * Me.Swrd))))
                        THConstVars.CannotDoKeydown = True
                        Do While (Me.SwingSwordSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                            Application.DoEvents()
                        Loop
                        THConstVars.CannotDoKeydown = False
                        HitOpponentsOnSquare(amount, Me.px, Me.py)
                    End If
                End If
            End If
        End Sub

        Private Function keyDownDisabled() As Boolean
            Return THConstVars.CannotDoKeydown Or Me.IsInMenu
        End Function

        Function inMindOfGuard() As Boolean
            Return IsControling And Strings.LCase(Me.Weapons(Me.WPos)) = "control"
        End Function

        Private Sub SwitchToWeapon(ByRef pos As Integer)
            If keyDownDisabled() Then
                Exit Sub
            End If
            Me.NStop = False
            Me.NNumber.Stop()
            Dim str As String = Strings.LCase(Me.Weapons(pos))
            If (Me.Weapons(pos) <> "") Then
                Dim flag As Boolean
                Select Case str
                    Case "gun"
                        flag = False
                        Me.NLS((DXSound.string_0 & "\nsgun.wav"), flag)
                        Exit Select
                    Case "sword"
                        flag = False
                        Me.NLS((DXSound.string_0 & "\nssword.wav"), flag)
                        Exit Select
                    Case "bombs"
                        flag = False
                        Me.NLS((DXSound.string_0 & "\nsneedle.wav"), flag)
                        Exit Select
                    Case "laser"
                        flag = False
                        Me.NLS((DXSound.string_0 & "\nslaser.wav"), flag)
                        Exit Select
                    Case "gmissile"
                        flag = False
                        Me.NLS((DXSound.string_0 & "\nsgmissile.wav"), flag)
                        Exit Select
                    Case "reflector"
                        flag = False
                        Me.NLS((DXSound.string_0 & "\nsreflector.wav"), flag)
                        Exit Select
                    Case "control"
                        flag = False
                        Me.NLS((DXSound.string_0 & "\nscontrol.wav"), flag)
                        Exit Select
                End Select
                Me.WPos = pos
                Me.NStop = True
            End If
        End Sub

        Private Sub Sword()
            Me.Grid(Me.px, Me.py) = 1
            Dim num As Integer = (Math.Round(CDbl((1.0! + Conversion.Int(CSng((2.0! * VBMath.Rnd)))))))
            If (num = 1) Then
                Me.h = ((Me.h + 5))
                Dim bCloseFirst As Boolean = True
                Dim bLoopSound As Boolean = False
                Dim performEffects As Boolean = False
                Dim x As Integer = 0
                Dim y As Integer = 0
                Dim dVolume As String = ""
                Dim waitTillDone As Boolean = False
                DXSound.PlaySound(Me.PickUpHealthSound, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
            Else
                Me.Swrd = ((Me.Swrd + 1))
            End If
        End Sub

        Private Sub TargetBeep()
            Dim flag As Boolean
            If inMindOfGuard() Then
                Dim controlledGuard As chall = Me.challs(CInt(Me.WControl))
                flag = CurrentOpponentPositions().Find(controlledGuard.x, controlledGuard.y, Me.WControl) IsNot Nothing
            Else
                flag = CurrentOpponentPositions().Find(Me.px, Me.py, Me.WControl) IsNot Nothing
            End If
            If flag Then
                Dim bCloseFirst As Boolean = False
                Dim bLoopSound As Boolean = True
                Dim performEffects As Boolean = False
                Dim x As Integer = 0
                Dim y As Integer = 0
                Dim dVolume As String = ""
                Dim waitTillDone As Boolean = False
                DXSound.PlaySound(Me.TargetSound, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
            Else
                Me.TargetSound.Stop()
            End If
        End Sub

        Public Sub ThingReplace(ByRef x As Integer, ByRef y As Integer, ByVal thing As Integer)
            Me.Grid(x, y) = thing
        End Sub

        Private Sub TooCloseToMachine()
            If (tooCloseToMachineTracker * frameTime >= 1000) Then
                tooCloseToMachineTracker = 0
                If (Me.HasTurnedOffMachine AndAlso (((Me.MachineX + &H61) >= Me.px) And ((Me.MachineY + &H61) >= Me.py))) Then
                    THConstVars.CannotDoKeydown = True
                    Dim bCloseFirst As Boolean = True
                    Dim bLoopSound As Boolean = False
                    Dim performEffects As Boolean = False
                    Dim x As Integer = 0
                    Dim y As Integer = 0
                    Dim dVolume As String = ""
                    Dim waitTillDone As Boolean = False
                    DXSound.PlaySound(Me.AlarmSound, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
                    waitTillDone = True
                    performEffects = False
                    bLoopSound = False
                    y = 0
                    x = 0
                    dVolume = ""
                    bCloseFirst = False
                    DXSound.PlaySound(Me.BigBlastSound, waitTillDone, performEffects, bLoopSound, y, x, dVolume, bCloseFirst)
                    Me.h = 0
                    Do While (Me.BigBlastSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                        Application.DoEvents()
                    Loop
                End If
            Else
                tooCloseToMachineTracker += 1
            End If
        End Sub

        Private Sub TSSRooms()
            Dim str As String
            Dim flag As Boolean
            If ((((Me.px > &H2A) And (Me.px < &H30)) And (Me.py > 180)) And (Me.py < 190)) Then
                If Not Me.HasBeenA Then
                    str = "r13.wav"
                    flag = False
                    DXSound.Radio(str, flag)
                    Me.HasBeenA = True
                End If
            Else
                Me.HasBeenA = False
            End If
            If ((((Me.px > 310) And (Me.px < 400)) And (Me.py > &H141)) And (Me.py < 400)) Then
                If Not Me.HasBeenB Then
                    str = "r14.wav"
                    flag = False
                    DXSound.Radio(str, flag)
                    Me.HasBeenB = True
                End If
            Else
                Me.HasBeenB = False
            End If
            If ((((Me.px > 220) And (Me.px < 270)) And (Me.py > &HAC)) And (Me.py < 230)) Then
                If Not Me.HasBeenC Then
                    str = "r15.wav"
                    flag = False
                    DXSound.Radio(str, flag)
                    Me.HasBeenC = True
                End If
            Else
                Me.HasBeenC = False
            End If
        End Sub

        Private Sub TurnGMissile(ByRef dir_Renamed As String)
            Dim flag As Boolean
            Me.NNumber.Stop()

            If (dir_Renamed = "l") Then
                If ((Me.GFront - 90) < 0) Then
                    Me.GFront = 270
                Else
                    Me.GFront = ((Me.GFront - 90))
                End If
            End If
            If (dir_Renamed = "r") Then
                If ((Me.GFront + 90) > 270) Then
                    Me.GFront = 0
                Else
                    Me.GFront = ((Me.GFront + 90))
                End If
            End If
            If (Me.GFront = 0) Then
                flag = False
                Me.NLS((DXSound.string_0 & "\nnorth.wav"), flag)
            End If
            If (Me.GFront = 90) Then
                flag = False
                Me.NLS((DXSound.string_0 & "\neast.wav"), flag)
            End If
            If (Me.GFront = 180) Then
                flag = False
                Me.NLS((DXSound.string_0 & "\nsouth.wav"), flag)
            End If
            If (Me.GFront = 270) Then
                flag = False
                Me.NLS((DXSound.string_0 & "\nwest.wav"), flag)
            End If
            Me.NStop = True
        End Sub

        Public Sub UnmuteSounds()
            Dim flag As Boolean
            Dim flag2 As Boolean
            Dim flag3 As Boolean
            Dim num As Integer
            Dim num2 As Integer
            Dim str As String
            Dim flag4 As Boolean
            Me.WaterSound.SetVolume(0)
            If (Me.IsInWater And (Me.WDepth > 0)) Then
                flag = False
                flag2 = True
                flag3 = False
                num = 0
                num2 = 0
                str = ""
                flag4 = False
                DXSound.PlaySound(Me.WaterSound, flag, flag2, flag3, num, num2, str, flag4)
            Else
                Me.WaterSound.Stop()
            End If
            Me.TargetSound.SetVolume(0)
            Me.MachineSound.SetVolume(0)
            If (Not Me.HasTurnedOffMachine And Not Me.HasBlownUpMachine) Then
                flag4 = False
                flag3 = True
                flag2 = False
                num2 = 0
                num = 0
                str = ""
                flag = False
                DXSound.PlaySound(Me.MachineSound, flag4, flag3, flag2, num2, num, str, flag)
            Else
                Me.MachineSound.Stop()
            End If
            Me.ReflectorSound.SetVolume(0)
            If Me.DoingReflector Then
                flag4 = False
                flag3 = True
                flag2 = False
                num2 = 0
                num = 0
                str = ""
                flag = False
                DXSound.PlaySound(Me.ReflectorSound, flag4, flag3, flag2, num2, num, str, flag)
            Else
                Me.ReflectorSound.Stop()
            End If
        End Sub

        Private Sub UseControler()
            If IsFightingLast Then
                Exit Sub
            End If
            Dim flag As Boolean
            Dim flag2 As Boolean
            Dim flag3 As Boolean
            Dim num As Integer
            Dim num2 As Integer
            Dim str As String
            Dim flag4 As Boolean
            If Not Me.IsFull Then
                flag = True
                flag2 = False
                flag3 = False
                num = 0
                num2 = 0
                str = ""
                flag4 = False
                DXSound.PlaySound(Me.AccessDeniedSound, flag, flag2, flag3, num, num2, str, flag4)
            ElseIf ((Me.AControl > 0) AndAlso Not Me.IsLaunchingControl) Then
                If Not Me.UnlimitedBullets Then
                    Me.AControl = ((Me.AControl - 1))
                End If
                Me.DisControl = 1
                controlLaunchTracker = 0
                THConstVars.CannotDoKeydown = True
                flag4 = True
                flag3 = False
                flag2 = False
                num2 = 0
                num = 0
                str = ""
                flag = False
                DXSound.PlaySound(Me.ControlLaunchSound, flag4, flag3, flag2, num2, num, str, flag)
                Me.IsLaunchingControl = True
            End If
        End Sub

        Private Sub UseReflector()
            If (Me.short_3 > 0) Then
                If Not Me.UnlimitedBullets Then
                    Me.short_3 = ((Me.short_3 - 1))
                End If
                ResetReflectorTiming()
                Me.DoingReflector = True
                Dim bCloseFirst As Boolean = True
                Dim bLoopSound As Boolean = True
                Dim performEffects As Boolean = False
                Dim x As Integer = 0
                Dim y As Integer = 0
                Dim dVolume As String = ""
                Dim waitTillDone As Boolean = False
                DXSound.PlaySound(Me.ReflectorSound, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
            End If
        End Sub

        Private Sub UseWeapon()
            If keyDownDisabled() Then
                Exit Sub
            End If
            If Me.IsInWater And Me.WDepth > 0 Then
                Exit Sub
            End If
            Dim w As String = Strings.LCase(Me.Weapons(Me.WPos))
            ' If this is a fire-once weapon, and right now the player is not holding down the action button,
            ' or this is a rapid-fire weapon.
            If fireRates(w) = 0 And Not pressedActionButtonInLastTick Or fireRates(w) > 0 And (DateTime.Now - fireDate).TotalMilliseconds() >= fireRates(w) Then
                pressedActionButtonInLastTick = True
                Select Case w
                    Case "gun"
                        Me.shoot()
                        Exit Select
                    Case "sword"
                        Me.SwingSword()
                        Exit Select
                    Case "bombs"
                        Me.Bomb()
                        Exit Select
                    Case "laser"
                        Me.ShootLaser()
                        Exit Select
                    Case "gmissile"
                        Me.FireRemoteControlMissile()
                        Exit Select
                    Case "reflector"
                        Me.UseReflector()
                        Exit Select
                    Case "control"
                        If Not inMindOfGuard() Then
                            Me.UseControler()
                        Else
                            challs(WControl).ControlChall(chall.ControlAction.fireWeapon)
                        End If
                        Exit Select
                End Select
                fireDate = DateTime.Now
            End If
        End Sub

        Private Sub v1(ByRef string_2 As String)
            Dim nWait As Boolean = False
            Me.NLS((DXSound.NumPath & "\" & string_2 & ".wav"), nWait)
            If Not Me.NStop Then
                Me.NumWait()

                If Me.NStop Then
                End If
            End If
        End Sub

        Private Sub v2(ByRef string_2 As String)
            Dim flag As Boolean
            If ((Conversion.Val(CStr(string_2)) >= 1) And (Conversion.Val(CStr(string_2)) <= 20)) Then
                flag = False
                Me.NLS((DXSound.NumPath & "\" & Conversions.ToString(Conversion.Val(CStr(string_2))) & ".wav"), flag)
                If Not Me.NStop Then
                    Me.NumWait()

                    If Not Me.NStop Then
                    End If
                End If
            Else
                If (Strings.Mid(string_2, 1, 1) <> "0") Then
                    flag = False
                    Me.NLS((DXSound.NumPath & "\" & Strings.Mid(string_2, 1, 1) & "0.wav"), flag)
                    If Me.NStop Then
                        Return
                    End If
                    Me.NumWait()

                    If Me.NStop Then
                        Return
                    End If
                End If
                If (Strings.Mid(string_2, 2, 1) <> "0") Then
                    flag = False
                    Me.NLS((DXSound.NumPath & "\" & Strings.Mid(string_2, 2, 1) & ".wav"), flag)
                    If Not Me.NStop Then
                        Me.NumWait()

                        If Me.NStop Then
                        End If
                    End If
                End If
            End If
        End Sub

        Private Sub v3(ByRef string_2 As String)
            If (Conversion.Val(Strings.Mid(string_2, 1, 1)) > 0) Then
                Dim nWait As Boolean = False
                Me.NLS((DXSound.NumPath & "\" & Strings.Mid(string_2, 1, 1) & ".wav"), nWait)
                If Not Me.NStop Then
                    Me.NumWait()

                    If Not Me.NStop Then
                        nWait = False
                        Me.NLS((DXSound.NumPath & "\100.wav"), nWait)
                        If Not Me.NStop Then
                            Me.NumWait()

                            If Not Me.NStop Then
                                Me.v2(Strings.Mid(string_2, 2, 2))
                            End If
                        End If
                    End If
                End If
            Else
                Me.v2(Strings.Mid(string_2, 2, 2))
            End If
        End Sub

        Private Sub v4(ByRef string_2 As String)
            If (Conversion.Val(Strings.Mid(string_2, 1, 1)) >= 1) Then
                Dim nWait As Boolean = False
                Me.NLS((DXSound.NumPath & "\" & Strings.Mid(string_2, 1, 1) & ".wav"), nWait)
                If Not Me.NStop Then
                    Me.NumWait()

                    If Not Me.NStop Then
                        nWait = False
                        Me.NLS((DXSound.NumPath & "\1000.wav"), nWait)
                        If Not Me.NStop Then
                            Me.NumWait()

                            If Not Me.NStop Then
                                Me.v3(Strings.Mid(string_2, 2, 3))
                            End If
                        End If
                    End If
                End If
            Else
                Me.v3(Strings.Mid(string_2, 2, 3))
            End If
        End Sub

        Private Sub v5(ByRef string_2 As String)
            Me.v2(Strings.Mid(string_2, 1, 2))
            If Not Me.NStop Then
                Dim nWait As Boolean = False
                Me.NLS((DXSound.NumPath & "\1000.wav"), nWait)
                If Not Me.NStop Then
                    Me.NumWait()

                    If Not Me.NStop Then
                        Me.v3(Strings.Mid(string_2, 3, 3))
                    End If
                End If
            End If
        End Sub

        Private Sub v6(ByRef string_2 As String)
            Me.v3(Strings.Mid(string_2, 1, 3))
            If Not Me.NStop Then
                Me.NumWait()

                If Not Me.NStop Then
                    If (Strings.Mid(string_2, 1, 3) <> "000") Then
                        Dim nWait As Boolean = False
                        Me.NLS((DXSound.NumPath & "\1000.wav"), nWait)
                        If Me.NStop Then
                            Return
                        End If
                    End If
                    Me.NumWait()

                    If Not Me.NStop Then
                        Me.v3(Strings.Mid(string_2, 4, 3))
                    End If
                End If
            End If
        End Sub

        Private Sub v7(ByRef string_2 As String)
            If (Strings.Mid(string_2, 1, 1) <> "0") Then
                Dim nWait As Boolean = False
                Me.NLS((DXSound.NumPath & "\" & Strings.Mid(string_2, 1, 1) & ".wav"), nWait)
                If Me.NStop Then
                    Return
                End If
                Me.NumWait()

                If Me.NStop Then
                    Return
                End If
                nWait = False
                Me.NLS((DXSound.NumPath & "\1000000.wav"), nWait)
                If Me.NStop Then
                    Return
                End If
                Me.NumWait()

                If Me.NStop Then
                    Return
                End If
            End If
            If Not Me.NStop Then
                Me.v6(Strings.Mid(string_2, 2, 6))
            End If
        End Sub

        Private Sub v8(ByRef string_2 As String)
            Me.v2(Strings.Mid(string_2, 1, 2))
            If Not Me.NStop Then
                Me.NumWait()

                If Not Me.NStop Then
                    Dim nWait As Boolean = False
                    Me.NLS((DXSound.NumPath & "\1000000.wav"), nWait)
                    If Not Me.NStop Then
                        Me.NumWait()

                        If Not Me.NStop Then
                            Me.v6(Strings.Mid(string_2, 3, 6))
                        End If
                    End If
                End If
            End If
        End Sub

        Private Sub v9(ByRef string_2 As String)
            Me.v3(Strings.Mid(string_2, 1, 3))
            If Not Me.NStop Then
                Me.NumWait()

                If Not Me.NStop Then
                    Dim nWait As Boolean = False
                    Me.NLS((DXSound.NumPath & "\1000000.wav"), nWait)
                    If Not Me.NStop Then
                        Me.NumWait()

                        If Not Me.NStop Then
                            Me.v6(Strings.Mid(string_2, 4, 6))
                        End If
                    End If
                End If
            End If
        End Sub

        Private Sub VoiceNumber(ByVal number As Long)
            Me.NNumber.Stop()
            Dim str As String = Conversion.Str(CLng(number))
            str = Strings.Mid(str, 2, (Strings.Len(str) - 1))
            Select Case (Strings.Len(str))
                Case 1
                    Me.v1(str)
                    Exit Select
                Case 2
                    Me.v2(str)
                    Exit Select
                Case 3
                    Me.v3(str)
                    Exit Select
                Case 4
                    Me.v4(str)
                    Exit Select
                Case 5
                    Me.v5(str)
                    Exit Select
                Case 6
                    Me.v6(str)
                    Exit Select
                Case 7
                    Me.v7(str)
                    Exit Select
                Case 8
                    Me.v8(str)
                    Exit Select
                Case 9
                    Me.v9(str)
                    Exit Select
            End Select
        End Sub

        Public Sub Won()
            If Not Me.HasKilledMouse Then
                Me.HasKilledMouse = True
            Else
                Me.IsEscapingFromBomb = False
                THConstVars.CannotDoKeydown = True
                Me.MuteSounds()
                Dim bCloseFirst As Boolean = True
                Dim bLoopSound As Boolean = False
                Dim performEffects As Boolean = False
                Dim x As Integer = 0
                Dim y As Integer = 0
                Dim dVolume As String = ""
                Dim waitTillDone As Boolean = False
                DXSound.PlaySound(Me.TeleportSound, bCloseFirst, bLoopSound, performEffects, x, y, dVolume, waitTillDone)
                Me.WonSound = modDirectShow.LoadMP3((DXSound.SoundPath & "\won.mp3"))
                Do While (Me.TeleportSound.GetStatus = CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING)
                    Application.DoEvents()
                Loop
                Me.FinalDuelSound.Stop()
                dVolume = "r11.wav"
                waitTillDone = True
                DXSound.Radio(dVolume, waitTillDone)
                Me.WonSound.Run()
                Interaction.MsgBox("Congratulations, you win!", MsgBoxStyle.Exclamation, "End")
                Me.ShutDown()
            End If
        End Sub

        Public Function getPageContent(url As String) As String
            Try
                If (webClient Is Nothing) Then
                    webClient = New WebClient()
                End If
                Dim output() As Byte = webClient.DownloadData(url)
                Dim Str As StringBuilder = New StringBuilder()
                For Each b As Byte In output
                    Str.Append(ChrW(b))
                Next b
                Return Str.ToString()
            Catch e As System.Net.WebException
                Return "failed"
            End Try
        End Function

        Private Sub updateTo(from As String, toVersion As String, comments As String)
            Me.Invoke(Sub()
                          Me.Text = "Downloading update, please wait..."
                          Me.ProgressBar1.Visible = True
                      End Sub
                      )
            Me.MenuSound = DXSound.LoadSound((DXSound.SoundPath & "\menus.wav"))
            Me.MenuSound.SetVolume(0)
            DXSound.PlaySound(Me.MenuSound, True, True, False, 0, 0, "", False)
            downloadUpdate("https://github.com/munawarb/Treasure-Hunt/archive/master.zip", "master.zip")
        End Sub

        Private Sub downloadUpdate(url As String, localPath As String)
            If (webClient Is Nothing) Then
                webClient = New WebClient()
            End If
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12
            AddHandler webClient.DownloadFileCompleted, New System.ComponentModel.AsyncCompletedEventHandler(AddressOf downloadComplete)
            AddHandler webClient.DownloadProgressChanged, New DownloadProgressChangedEventHandler(AddressOf progressUpdated)
            webClient.DownloadFileAsync(New Uri(url), localPath)
        End Sub

        Private Sub progressUpdated(sender As Object, e As DownloadProgressChangedEventArgs)
            Dim progressPercentage As Integer = e.BytesReceived / totalSize * 100
            System.Diagnostics.Debug.WriteLine(progressPercentage)
            If (progressPercentage <> Me.lastProgress) Then
                Me.lastProgress = progressPercentage
                ProgressBar1.Invoke(Sub() ProgressBar1.Value = Me.lastProgress)
            End If
        End Sub

        Private Sub downloadComplete(sender As Object, e As System.ComponentModel.AsyncCompletedEventArgs)
            ProgressBar1.Visible = False
            Me.MenuSound.Stop()
            If (Not e.Error Is Nothing) Then
                downloadError = True
            End If
            completedDownload = True
            If (Not downloadError) Then
                MessageBox.Show("The update download is complete. Click OK to begin installing. Treasure Hunt will restart once the update is complete.", "Download Complete", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
                System.Diagnostics.Process.Start("Updater.exe", "th.exe")
            Else
                MessageBox.Show("The update failed to download. Click OK to close the game.", "Update Failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End If
            THF.F.ShutDown()
        End Sub


        Private Function isUpdating() As Boolean
            Dim updatever As String = getPageContent("https://raw.githubusercontent.com/munawarb/Treasure-Hunt/master/bin/Debug/version.dat")
            If (updatever.Equals("failed")) Then
                Return False
            End If
            Dim newVersion As Single = Single.Parse(updatever, CultureInfo.InvariantCulture.NumberFormat)
            Dim oldVersion As Single = Single.Parse(Me.AppVersion, CultureInfo.InvariantCulture.NumberFormat)
            If (oldVersion < newVersion) Then
                Dim download As DialogResult = MessageBox.Show("Treasure Hunt version " & newVersion & " is available. You are running version " & oldVersion & ". Would you like to download version " & newVersion & " now?", "Update Available", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                If (download = DialogResult.Yes) Then
                    updateTo(Me.AppVersion, updatever, Nothing)
                    Return True
                Else
                    Return False
                End If
            End If
            Return False
        End Function


        ' Fields
        Private components As IContainer
        Private Const SupplyRoomX As Integer = &H2E
        Private Const SupplyRoomY As Integer = 180
        Private Const LookRange As Integer = 20
        Private Const Subs As Integer = 9
        Private Const KeyTime As Single = 1.0!
        Private Const MGun As String = "gun"
        Private Const MSword As String = "sword"
        Private Const MBomb As String = "bombs"
        Private Const MLaser As String = "laser"
        Private Const string_0 As String = "gmissile"
        Private Const string_1 As String = "reflector"
        Private Const MControl As String = "control"
        Private Const PRange As Integer = 5
        Private Const SubLength As Single = 5.0!
        Private ClickSound As DirectSoundSecondaryBuffer8
        Private directSoundSecondaryBuffer8_0 As DirectSoundSecondaryBuffer8
        Private NLoadSuccessfulSound As DirectSoundSecondaryBuffer8
        Private NNumber As DirectSoundSecondaryBuffer8
        Private Const Def_Freq As Integer = &HAC44
        Private Const Min_Freq As Integer = &H5A3C
        Private Const Max_Freq As Integer = &H1831C
        Private Const Background_Def_Vol As Integer = -1600
        Private CurrentFreq As Integer
        Public CaughtSound As DirectSoundSecondaryBuffer8
        Public CheatFileSound As DirectSoundSecondaryBuffer8
        Private IntDialogueSound As IMediaControl
        Public CFootstepSound As DirectSoundSecondaryBuffer8
        Private NeedleLaunchSound As DirectSoundSecondaryBuffer8
        Private NeedleHitSound As DirectSoundSecondaryBuffer8
        Private ControlLaunchSound As DirectSoundSecondaryBuffer8
        Private ControlHitSound As DirectSoundSecondaryBuffer8
        Private LockDoorSound As DirectSoundSecondaryBuffer8
        Private UnlockDoorSound As DirectSoundSecondaryBuffer8
        Private ShieldSound As DirectSoundSecondaryBuffer8
        Private EmptySound As DirectSoundSecondaryBuffer8
        Private MenuSound As DirectSoundSecondaryBuffer8
        Public TargetSound As DirectSoundSecondaryBuffer8
        Public RadioSound As DirectSoundSecondaryBuffer8
        Public directSoundSecondaryBuffer8_1 As DirectSoundSecondaryBuffer8
        Private MachineSound As DirectSoundSecondaryBuffer8
        Private MachineTurnOffSound As DirectSoundSecondaryBuffer8
        Private MachineExplodeSound As DirectSoundSecondaryBuffer8
        Private BLastFightBeginSound As DirectSoundSecondaryBuffer8
        Private PassageSound As DirectSoundSecondaryBuffer8()
        Private DoorSound As DirectSoundSecondaryBuffer8()
        Private OpenDoorSound As DirectSoundSecondaryBuffer8
        Private CloseDoorSound As DirectSoundSecondaryBuffer8
        Public directSoundSecondaryBuffer8_2 As DirectSoundSecondaryBuffer8
        Private PickUpSWeaponSound As DirectSoundSecondaryBuffer8
        Private LaserGunSound As DirectSoundSecondaryBuffer8
        Private GLaunchSound As DirectSoundSecondaryBuffer8
        Public GetSound As DirectSoundSecondaryBuffer8
        Private TurnKnobSound As DirectSoundSecondaryBuffer8
        Private directSoundSecondaryBuffer8_3 As DirectSoundSecondaryBuffer8
        Private ReflectorSound As DirectSoundSecondaryBuffer8
        Private directSoundSecondaryBuffer8_4 As DirectSoundSecondaryBuffer8
        Private BPCLogoSound As DirectSoundSecondaryBuffer8
        Private BombBeepSound As DirectSoundSecondaryBuffer8
        Private BigBlastSound As DirectSoundSecondaryBuffer8
        Private BombAlarmSound As DirectSoundSecondaryBuffer8
        Private directSoundSecondaryBuffer8_5 As DirectSoundSecondaryBuffer8
        Private WonSound As IMediaControl
        Private directSoundSecondaryBuffer8_6 As DirectSoundSecondaryBuffer8
        Public GExplodeSound As DirectSoundSecondaryBuffer8
        Private DisChestSound As DirectSoundSecondaryBuffer8
        Private AccessDeniedSound As DirectSoundSecondaryBuffer8
        Private DestroyWallSound As DirectSoundSecondaryBuffer8
        Public BeepSound As DirectSoundSecondaryBuffer8
        Private VaultUpSound As DirectSoundSecondaryBuffer8
        Public BackToVaultSound As DirectSoundSecondaryBuffer8
        Private BreathSound As DirectSoundSecondaryBuffer8
        Public SwimSound As DirectSoundSecondaryBuffer8
        Public WaterSound As DirectSoundSecondaryBuffer8
        Public JumpInWaterSound As DirectSoundSecondaryBuffer8
        Public TalkToBrutusSound As DirectSoundSecondaryBuffer8
        Public KillBrutusSound As DirectSoundSecondaryBuffer8
        Private RegSound As DirectSoundSecondaryBuffer8
        Private IntroSound As IMediaControl
        Private directSoundSecondaryBuffer8_7 As DirectSoundSecondaryBuffer8
        Private LastFightBeginSound As DirectSoundSecondaryBuffer8
        Private WallCrashSound As DirectSoundSecondaryBuffer8
        Private WorkedPanelSound As DirectSoundSecondaryBuffer8
        Private PickUpHealthSound As DirectSoundSecondaryBuffer8
        Private AlarmSound As DirectSoundSecondaryBuffer8
        Public FinalDuelSound As DirectSoundSecondaryBuffer8
        Public BackgroundSound As DirectSoundSecondaryBuffer8
        Public TeleportSound As DirectSoundSecondaryBuffer8
        Public CharHitSound As DirectSoundSecondaryBuffer8
        Private GunSound As DirectSoundSecondaryBuffer8
        Public DuelSound As DirectSoundSecondaryBuffer8
        Private Footstep1Sound As DirectSoundSecondaryBuffer8
        Private Footstep2Sound As DirectSoundSecondaryBuffer8
        Public CharDieSound As DirectSoundSecondaryBuffer8
        Private SwingSwordSound As DirectSoundSecondaryBuffer8
        Public Treasure As Integer
        Public Wall As Integer
        Public Key As Integer
        Public ControlPanel As Integer
        Public h As Integer
        Private Const MapWidth As Integer = 400
        Private Const MapHeight As Integer = 400
        Private Const DefaultGuardCount As Integer = 10000
        Private Const WeaponSlotCount As Integer = 7
        Public x As Integer = MapWidth
        Public y As Integer = MapHeight
        Private Grid(0 To Me.x, 0 To Me.y) As Integer
        Private BGrid(0 To Me.x + 1, 0 To Me.y + 1) As Integer
        Private CGrid(0 To Me.x + 1, 0 To Me.y + 1) As Single
        Private Swrd As Integer
        Private Bullets As Integer
        Private Accuracy As Integer
        Private IStuff As Integer
        Private stuff As String()
        Private KeyX As Integer
        Private KeyY As Integer
        Private PanelX As Integer
        Private PanelY As Integer
        Private WinX As Integer
        Private WinY As Integer
        Public px As Integer
        Public py As Integer
        Public ch As Integer
        Private lvl As Integer
        Private HasKey As Boolean
        Private WorkedPanel As Boolean
        Private bombs As Integer
        Public Points As Integer
        Private challs As chall()
        Private indexedRoster As chall()
        Private opponentIndex As OpponentPositions
        Public NumAlert As Integer
        Public ChallNum As Integer
        Public challenger As Integer
        Public isdone As Boolean
        Public AllCurrentFights As Integer
        Public HasCalledMore As Boolean
        Private TeleportsAreClosed As Boolean
        Public DetectRange As Integer
        Public IsOnAlarm As Boolean
        Public UnlimitedHealth As Boolean
        Public UnlimitedBullets As Boolean
        Public AppVersion As String
        Private recruitmentDispatchActive As Boolean
        Public IsFightingLast As Boolean
        Public RBomb As Integer
        Public IsFull As Boolean
        Private temp As Object
        Public IsInWater As Boolean
        Public WH As Integer
        Public WDepth As Integer
        Public IsResting As Boolean
        Public DidNotSwim As Integer
        Public Water As Integer
        Private WarnedOfHealth As Boolean
        Private WTime As String
        Private short_0 As Integer
        Private SubPX As Integer
        Private SubPY As Integer
        Private TX As Integer
        Private TY As Integer
        Public HasKilledBrutus As Boolean
        Private Weapons As String()
        Private WPos As Integer
        Private Laser As Integer
        Private GFront As Integer
        Public GX As Integer
        Public GY As Integer
        Private IsDoingGMissile As Boolean

        Friend ReadOnly Property HasActiveGuidedMissile As Boolean
            Get
                Return IsDoingGMissile
            End Get
        End Property
        Private Missile As Integer
        Public short_1 As Integer
        Public RMissile As Integer
        Private GSpeed As Integer
        Private Const MaxMissileSampleMilliseconds As Integer = 100
        Private missileLastTimestamp As Long = -1
        Private missileElapsedTicks As Long
        Private gameplayFrameActive As Boolean
        Public Mine As Integer
        Private MineControl As Integer
        Private MineGuard As Integer
        Private MineX As Integer
        Private MineY As Integer
        Private BlewUpMineControl As Boolean
        Private NStop As Boolean
        Private ALaser As Integer
        Private short_2 As Integer
        Private Reflector As Integer
        Private short_3 As Integer
        Public DoingReflector As Boolean
        Private RCount As Integer
        Private TheString As String
        Private IsInPauseState As Boolean
        Private HasDoneInit As Boolean
        Public IsEscapingFromBomb As Boolean
        Private HasShutDownCard As Boolean
        Private HasBlownUpMachine As Boolean
        Private HasTurnedOffMachine As Boolean
        Private Machine As Integer
        Private MachineX As Integer
        Private MachineY As Integer
        Public Mouse As Integer
        Private ExitX As Integer
        Private ExitY As Integer
        Private JustCameFromWater As Boolean
        Private test As Integer
        Private DisableTeleports As Boolean
        Private PassageMarker As Integer
        Public ClosedDoor As Integer
        Public OpenDoor As Integer
        Private IsWaitingForMachine As Boolean
        Public HasKilledMouse As Boolean
        Public HasKilledBrutus2 As Boolean
        Public HasMainKey As Boolean
        Public LockedDoor As Integer
        Private SGen As Integer
        ' The nominal 600-second interval previously took about 949.52 seconds.
        Private Const SupplyRestockSeconds As Integer = 600
        Private Const SupplyRestockProgressSteps As Integer = 60000
        Private Const SupplyRestockStallMilliseconds As Integer = 250
        Private supplyRestockElapsedTicks As Long
        Private supplyRestockLastTimestamp As Long?
        Private EBomb As Integer
        Private CMachine As Integer
        Public ChallAmount As Integer
        Private MenuPos As Integer
        Private IsInMenu As Boolean
        Public DefCaption As String
        Private HasBeenA As Boolean
        Private HasBeenB As Boolean
        Private HasBeenC As Boolean
        Private CA As Integer
        Private C As Single()
        Public ChallWithKey As Integer
        Public JamesBrutus As Integer
        Public IsControling As Boolean
        Public SControl As Integer
        Private AControl As Integer
        Public WControl As Long
        Private controler As Integer
        Private IsLaunchingControl As Boolean
        Private DisControl As Integer
        Private DisNeedle As Integer
        Private IsLaunchingNeedle As Boolean
        Private WNeedle As Integer
        Private IsFirstTimeLoading As Boolean
        Private V As Integer
        ' How many milliseconds between each fire of this weapon if the fire button is being held down.
        Private fireRates As Dictionary(Of String, Integer) = New Dictionary(Of String, Integer) From {{"gun", 100}, {"sword", 500}, {"bombs", 0}, {"laser", 500}, {"gmissile", 0}, {"reflector", 0}, {"control", 0}}
        Private fireDate As DateTime = DateTime.Now
        Private whichFootstep As Integer
        Private maxFootsteps As Integer = 2
        Private frameTime As Integer = 10 ' Number of ms per frame
        Dim movedInLastTick As Boolean = False ' Controls how fast the player can move, and also prevents the rapid-fire of remote missile commands
        Dim pressedActionButtonInLastTick As Boolean = False
        Private pendingKeyUp As Boolean ' In case keyUp fires before keyDown completes
        Private inKeyDown As Boolean
        Friend WithEvents ProgressBar1 As ProgressBar
        Private webClient As WebClient
        Private downloadError As Boolean
        Private completedDownload As Boolean
        Private lastProgress As Integer
        Private totalSize As Integer = 99047691
        Friend WithEvents Timer1 As Timer
        ' The old nominal 30-second counter lasted about 47.5 seconds with native timer delivery.
        Private Const ReflectorDurationSeconds As Integer = 48
        Private Const ReflectorStallMilliseconds As Integer = 250
        Private reflectorElapsedTicks As Long
        Private reflectorLastTimestamp As Long?
        Private frameTracker As Integer = 0
        Private maxDepth As Integer = 30
        ' The old nominal one-second water checkpoint measured about 1.603 seconds on Windows.
        Private Const WaterCheckpointMilliseconds As Integer = 1600
        Private Const WaterStallMilliseconds As Integer = 250
        Private waterElapsedTicks As Long
        Private waterLastTimestamp As Long?
        Private needleTracker As Integer
        Private escapeCountdown As MissionCountdownClock
        Private machineCountdown As MissionCountdownClock
        ' The nominal 60-second effect lasted approximately 97.43 seconds under native timer delivery.
        Private Const MindControlDurationSeconds As Integer = 97
        Private Const MindControlCheckpointCount As Integer = 61
        Private Const MindControlStallMilliseconds As Integer = 250
        Private mindControlCheckpointProgress As Long
        Private mindControlLastTimestamp As Long?
        Private tooCloseToMachineTracker As Integer
        Private controlLaunchTracker As Integer
        ' The directions the player can swim in
        Enum SwimDirection
            north
            south
            east
            west
            up
            down
        End Enum
        ' All the durections the player can move in
        Enum WalkDirection
            north
            south
            east
            west
        End Enum
        ' All the things we can do with the background music
        Enum VolumeAction
            up
            down
            mute
            unmute
        End Enum
        ' Everything we can do with a remote controlled missile
        Enum MissileAction
            turnLeft
            turnRight
            speedUp
            slowDown
        End Enum
        ' How speech rate can be changed
        Enum SpeechRate
            quicker
            slower
            normal
        End Enum

    End Class
End Namespace

