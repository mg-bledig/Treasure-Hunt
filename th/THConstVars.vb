Imports Microsoft.VisualBasic
Imports Microsoft.VisualBasic.CompilerServices
Imports System
Imports System.Globalization
Imports System.IO
Imports System.Runtime.CompilerServices
Imports System.Threading
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

Namespace th
    <StandardModule> _
    Friend NotInheritable Class THConstVars
        ' Methods
        <DllImport("kernel32.dll", CharSet:=CharSet.Ansi, SetLastError:=True, ExactSpelling:=True)> _
        Private Shared Function GetTickCount() As Long
        End Function

        Private Shared handlingFatalError As Integer

        Public Shared Sub handleException(e As Exception, timer As System.Windows.Forms.Timer,
                                          <CallerMemberName> Optional caller As String = "")
            ' The error dialog pumps messages. Keep the first fatal error in charge of shutdown.
            If Interlocked.Exchange(handlingFatalError, 1) <> 0 Then Return

            Try
                Try
                    If timer IsNot Nothing Then timer.Stop()
                Catch
                    ' A timer failure cannot replace the exception that caused shutdown.
                End Try

                Dim logPath As String = Nothing
                Try
                    logPath = WriteErrorLog(e, caller)
                Catch
                    ' Even a failure preparing the entry must leave the original error visible.
                End Try
                Dim logStatus As String = "The error log could not be written."
                If logPath IsNot Nothing Then logStatus = "The error log was saved to " & logPath & "."

                Interaction.MsgBox(e.GetType().FullName & ": " & ErrorMessage(e) & Environment.NewLine &
                                   "Treasure Hunt can't continue. " & logStatus, MsgBoxStyle.Critical, "Error")
            Finally
                Try
                    If THF.F IsNot Nothing Then THF.F.ShutDown()
                Finally
                    ' Startup can fail before the main form exists, or cleanup can fail.
                    Environment.Exit(1)
                End Try
            End Try
        End Sub

        Private Shared Function WriteErrorLog(e As Exception, caller As String) As String
            Dim timestamp As String = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            Dim version As String = If(THF.F Is Nothing, Nothing, THF.F.AppVersion)
            Dim context As String = "Treasure Hunt"
            If Not String.IsNullOrEmpty(version) Then context &= " " & version
            If Not String.IsNullOrEmpty(caller) Then context &= " | " & caller

            Dim entry As String = Environment.NewLine & "[" & timestamp & "] " & context & Environment.NewLine &
                DescribeException(e) & Environment.NewLine

            Dim primaryPath As String = TryAppendErrorLog(entry, temporary:=False)
            If primaryPath IsNot Nothing Then Return primaryPath
            Return TryAppendErrorLog(entry, temporary:=True)
        End Function

        Private Shared Function TryAppendErrorLog(entry As String, temporary As Boolean) As String
            Try
                Dim folder As String
                If temporary Then
                    folder = Path.Combine(Path.GetTempPath(), "TreasureHunt")
                    Directory.CreateDirectory(folder)
                Else
                    folder = Path.GetDirectoryName(GetType(THConstVars).Assembly.Location)
                End If
                Dim logPath As String = Path.Combine(folder, "error.log")
                File.AppendAllText(logPath, entry)
                Return logPath
            Catch
                ' Logging is best effort. Preserve the original exception for the dialog.
                Return Nothing
            End Try
        End Function

        Private Shared Function DescribeException(e As Exception) As String
            Try
                Return e.ToString()
            Catch
                ' Some exception implementations override ToString or Message.
                Dim details As New System.Text.StringBuilder()
                While e IsNot Nothing
                    details.AppendLine(e.GetType().FullName & ": " & ErrorMessage(e))
                    Try
                        details.AppendLine(e.StackTrace)
                    Catch
                        details.AppendLine("Stack trace unavailable.")
                    End Try
                    e = e.InnerException
                End While
                Return details.ToString()
            End Try
        End Function

        Private Shared Function ErrorMessage(e As Exception) As String
            Try
                Return e.Message
            Catch
                Return "Exception message unavailable."
            End Try
        End Function

        Public Shared Sub MWait(ByVal TimeToWait As Long)
            Dim num As Long = (THConstVars.GetTickCount + TimeToWait)
            Do While (THConstVars.GetTickCount <= num)
                Application.DoEvents
            Loop
        End Sub

        Public Shared Sub smethod_0(ByRef MSG As String)
            Interaction.MsgBox(MSG, MsgBoxStyle.Critical, "Program Error")
        End Sub


        ' Fields
        Public Const Easy As Single = 1!
        Public Const Moderate As Single = 2!
        Public Const ModeratelyImpossible As Single = 3!
        Public Const Impossible As Single = 4!
        Public Shared IsShuttingDown As Boolean
        Public Shared CannotDoKeydown As Boolean
        Public Shared Difficulty As Single
        Public Shared Keys As Keys
        Public Const K_Brutus As Single = 1!
        Public Const k_Brutus2 As Single = 2!
        Public Const K_Mouse As Single = 3!
        Public Shared string_0 As String
    End Class
End Namespace

