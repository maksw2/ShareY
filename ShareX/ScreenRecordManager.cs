#region License Information (GPL v3)

/*
    ShareX - A program that allows you to take screenshots and share any file type
    Copyright (c) 2007-2026 ShareX Team

    This program is free software; you can redistribute it and/or
    modify it under the terms of the GNU General Public License
    as published by the Free Software Foundation; either version 2
    of the License, or (at your option) any later version.

    This program is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with this program; if not, write to the Free Software
    Foundation, Inc., 51 Franklin Street, Fifth Floor, Boston, MA  02110-1301, USA.

    Optionally you can also view the license at <http://www.gnu.org/licenses/>.
*/

#endregion License Information (GPL v3)

using ShareX.HelpersLib;
using ShareX.MediaLib;
using ShareX.Properties;
using ShareX.ScreenCaptureLib;
using ShareX.ScreenRecordingLib;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using NativeScreenRecorder = ShareX.ScreenRecordingLib.ScreenRecorder;

namespace ShareX
{
    public static class ScreenRecordManager
    {
        public static bool IsRecording { get; private set; }

        private static NativeScreenRecorder nativeRecorder;
        private static FFmpegCLIManager ffmpegRecorder;
        private static ScreenRecordForm recordForm;

        public static void StartStopRecording(ScreenRecordOutput outputType, ScreenRecordStartMethod startMethod, TaskSettings taskSettings)
        {
            if (IsRecording)
            {
                if (recordForm != null && !recordForm.IsDisposed)
                {
                    recordForm.StartStopRecording();
                }
            }
            else
            {
                StartRecording(outputType, taskSettings, startMethod);
            }
        }

        public static void StopRecording()
        {
            if (recordForm?.UseInProcessPause == false && recordForm.Status == ScreenRecordingStatus.Paused)
            {
                recordForm.StartStopRecording();
                return;
            }

            StopCurrentRecorder();
        }

        private static void StopCurrentRecorder()
        {
            if (recordForm?.RestartRequested == true)
            {
                nativeRecorder?.RequestAbort();
                ffmpegRecorder?.Close();
                return;
            }

            if (recordForm?.Status is ScreenRecordingStatus.Waiting or ScreenRecordingStatus.Working)
            {
                recordForm.AbortRecording();
                return;
            }

            if (recordForm?.Status == ScreenRecordingStatus.Aborted)
            {
                nativeRecorder?.RequestAbort();
            }
            else
            {
                nativeRecorder?.RequestStop();
            }

            ffmpegRecorder?.Close();
        }

        public static void PauseScreenRecording()
        {
            if (IsRecording && recordForm != null && !recordForm.IsDisposed)
            {
                recordForm.PauseResumeRecording();
            }
        }

        public static void AbortRecording()
        {
            if (IsRecording && recordForm != null && !recordForm.IsDisposed)
            {
                recordForm.AbortRecording();
            }
        }

        private static void StartRecording(ScreenRecordOutput outputType, TaskSettings taskSettings, ScreenRecordStartMethod startMethod)
        {
            TaskSettingsCapture settings = taskSettings.CaptureSettings;
            bool useNative = settings.ScreenRecordUseNative;
            bool isGif = outputType == ScreenRecordOutput.GIF;
            FFmpegOptions ffmpegOptions = null;

            if (!useNative)
            {
                if (!TaskHelpers.CheckFFmpeg(taskSettings))
                {
                    return;
                }

                ffmpegOptions = settings.FFmpegOptions.Copy();

                if (!ffmpegOptions.IsSourceSelected || (isGif && !ffmpegOptions.IsVideoSourceSelected))
                {
                    string message = isGif ? Resources.FFmpegGIFVideoSourceRequired :
                        Resources.FFmpeg_FFmpeg_video_and_audio_source_both_can_t_be__None__;
                    MessageBox.Show(message, ShareXResources.Name + " - " + Resources.FFmpeg_FFmpeg_error, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (isGif)
                {
                    ffmpegOptions.VideoCodec = FFmpegVideoCodec.gif;
                }
            }

            if (taskSettings.GeneralSettings.ToastWindowAutoHide)
            {
                NotificationForm.CloseActiveForm();
            }

            Rectangle region = Rectangle.Empty;
            TaskMetadata metadata = new TaskMetadata();

            switch (startMethod)
            {
                case ScreenRecordStartMethod.Region:
                    if (taskSettings.CaptureSettings.ScreenRecordTransparentRegion)
                    {
                        RegionCaptureTasks.GetRectangleRegionTransparent(out region);
                    }
                    else
                    {
                        RegionCaptureTasks.GetRectangleRegion(out region, out WindowInfo windowInfo, taskSettings.CaptureSettings.SurfaceOptions);
                        metadata.UpdateInfo(windowInfo);
                    }
                    break;
                case ScreenRecordStartMethod.ActiveWindow:
                    region = taskSettings.CaptureSettings.CaptureClientArea
                        ? CaptureHelpers.GetActiveWindowClientRectangle()
                        : CaptureHelpers.GetActiveWindowRectangle();
                    metadata.UpdateInfo(new WindowInfo(NativeMethods.GetForegroundWindow()));
                    break;
                case ScreenRecordStartMethod.CustomRegion:
                    region = taskSettings.CaptureSettings.CaptureCustomRegion;
                    break;
                case ScreenRecordStartMethod.LastRegion:
                    region = Program.Settings.ScreenRecordRegion;
                    break;
            }

            region = Rectangle.Intersect(region, CaptureHelpers.GetScreenBounds());
            if (useNative ? !isGif : ffmpegOptions.IsEvenSizeRequired)
            {
                region = CaptureHelpers.EvenRectangleSize(region);
            }

            if (IsRecording || nativeRecorder != null || !region.IsValid())
            {
                return;
            }

            Program.Settings.ScreenRecordRegion = region;
            IsRecording = true;
            recordForm = new ScreenRecordForm(region)
            {
                ActivateWindow = startMethod == ScreenRecordStartMethod.Region,
                Duration = taskSettings.CaptureSettings.ScreenRecordFixedDuration ? taskSettings.CaptureSettings.ScreenRecordDuration : 0,
                AskConfirmationOnAbort = taskSettings.CaptureSettings.ScreenRecordAskConfirmationOnAbort,
                UseInProcessPause = useNative,
                ExcludeFromCapture = useNative
            };
            recordForm.StopRequested += StopCurrentRecorder;
            recordForm.PauseRequested += () => nativeRecorder?.Pause();
            recordForm.ResumeRequested += () => nativeRecorder?.Resume(recordForm.RecordingRegion);
            recordForm.Show();

            string path = null;
            string error = null;
            bool aborted = false;
            bool completed = false;

            Task.Run(async () =>
            {
                string temporaryPath = null;
                try
                {
                    string extension = useNative ? (isGif ? "gif" : "mp4") : ffmpegOptions.Extension;
                    string folder = TaskHelpers.GetScreenshotsFolder(taskSettings, metadata);
                    string name = TaskHelpers.GetFileName(taskSettings, extension, metadata);
                    path = TaskHelpers.HandleExistsFile(folder, name, taskSettings);
                    if (string.IsNullOrEmpty(path))
                    {
                        aborted = true;
                        return;
                    }

                    temporaryPath = Path.Combine(Path.GetDirectoryName(path),
                        $"{Path.GetFileNameWithoutExtension(path)}-recording-{Guid.NewGuid():N}.{extension}");
                    if (!useNative)
                    {
                        if (RecordWithFFmpeg(temporaryPath, settings, ffmpegOptions))
                        {
                            recordForm.InvokeSafe(() =>
                            {
                                if (recordForm.Status != ScreenRecordingStatus.Aborted)
                                {
                                    File.Move(temporaryPath, path, true);
                                    recordForm.CompleteRecording();
                                    completed = true;
                                }
                            });
                        }

                        aborted = recordForm.Status == ScreenRecordingStatus.Aborted;
                        if (completed)
                        {
                            TaskHelpers.PlayNotificationSoundAsync(NotificationSound.ActionCompleted, taskSettings);
                        }

                        return;
                    }

                    var options = new RecordingOptions
                    {
                        OutputPath = temporaryPath,
                        Region = recordForm.RecordingRegion,
                        FramesPerSecond = isGif ? Math.Clamp(settings.GIFFPS, 1, 100) : Math.Clamp(settings.ScreenRecordFPS, 1, 240),
                        VideoBitrate = settings.ScreenRecordVideoBitrate * 1000,
                        CaptureSystemAudio = !isGif && settings.ScreenRecordSystemAudio,
                        CaptureMicrophone = !isGif && settings.ScreenRecordMicrophone,
                        SystemAudioDeviceId = settings.ScreenRecordSystemAudioDeviceId,
                        MicrophoneDeviceId = settings.ScreenRecordMicrophoneDeviceId,
                        CaptureCamera = settings.ScreenRecordCamera,
                        CameraDeviceId = settings.ScreenRecordCameraDeviceId,
                        CameraShape = Enum.IsDefined(settings.ScreenRecordCameraShape) ? settings.ScreenRecordCameraShape : CameraOverlayShape.Rectangle,
                        CameraWidthPercent = Math.Clamp(settings.ScreenRecordCameraWidthPercent, 5, 50),
                        CameraPosition = Enum.IsDefined(settings.ScreenRecordCameraPosition)
                            ? settings.ScreenRecordCameraPosition : CameraOverlayPosition.BottomRight,
                        RequireHardwareEncoder = settings.ScreenRecordRequireHardwareEncoder,
                        IncludeCursor = settings.ScreenRecordShowCursor,
                        Duration = settings.ScreenRecordFixedDuration ? TimeSpan.FromSeconds(settings.ScreenRecordDuration) : TimeSpan.Zero
                    };

                    bool restarting = false;
                    while (true)
                    {
                        if (restarting) recordForm.InvokeSafe(() => recordForm.PrepareForRestart());
                        try
                        {
                            nativeRecorder = new NativeScreenRecorder(options);
                            nativeRecorder.Diagnostic += message => DebugHelper.WriteLine("Native recorder: " + message);
                            nativeRecorder.EncodingProgressChanged += progress =>
                            {
                                recordForm.InvokeSafe(() =>
                                {
                                    if (progress == 0)
                                    {
                                        recordForm.ChangeState(ScreenRecordState.RecordingEnd);
                                        recordForm.ChangeState(ScreenRecordState.Encoding);
                                    }
                                    recordForm.ChangeStateProgress(progress);
                                });
                            };

                            recordForm.ChangeState(ScreenRecordState.BeforeStart);
                            await nativeRecorder.PrepareAsync();

                            if (!settings.ScreenRecordAutoStart && !restarting)
                            {
                                recordForm.RecordResetEvent.WaitOne();
                            }
                            else if (settings.ScreenRecordStartDelay > 0)
                            {
                                int delay = checked((int)(settings.ScreenRecordStartDelay * 1000));
                                recordForm.InvokeSafe(() => recordForm.StartCountdown(delay));
                                recordForm.RecordResetEvent.WaitOne(delay);
                            }

                            if (recordForm.Status is ScreenRecordingStatus.Aborted or ScreenRecordingStatus.Stopped)
                            {
                                aborted = true;
                                nativeRecorder.RequestAbort();
                                return;
                            }

                            if (recordForm.RecordingRegion != options.Region)
                            {
                                await nativeRecorder.DisposeAsync();
                                nativeRecorder = new NativeScreenRecorder(options with { Region = recordForm.RecordingRegion });
                                nativeRecorder.Diagnostic += message => DebugHelper.WriteLine("Native recorder: " + message);
                                nativeRecorder.EncodingProgressChanged += progress =>
                                    recordForm.InvokeSafe(() =>
                                    {
                                        if (progress == 0)
                                        {
                                            recordForm.ChangeState(ScreenRecordState.RecordingEnd);
                                            recordForm.ChangeState(ScreenRecordState.Encoding);
                                        }
                                        recordForm.ChangeStateProgress(progress);
                                    });
                                await nativeRecorder.PrepareAsync();
                            }

                            recordForm.ChangeState(ScreenRecordState.AfterStart);
                            await nativeRecorder.StartAsync();
                            if (recordForm.Status == ScreenRecordingStatus.Aborted)
                            {
                                nativeRecorder.RequestAbort();
                            }
                            else if (recordForm.Status == ScreenRecordingStatus.Stopped)
                            {
                                nativeRecorder.RequestStop();
                            }
                            else
                            {
                                recordForm.ChangeState(ScreenRecordState.AfterRecordingStart);
                            }

                            RecordingResult result = await nativeRecorder.Completion;
                            DebugHelper.WriteLine("Native recording: {0}, frames: {1}, dropped: {2}",
                                result.Encoder.Name, result.VideoFrames, result.DroppedVideoFrames);
                            aborted = recordForm.Status == ScreenRecordingStatus.Aborted;
                            if (recordForm.RestartRequested) { restarting = true; continue; }
                            if (!aborted)
                            {
                                File.Move(temporaryPath, path, true);
                                completed = true;
                                TaskHelpers.PlayNotificationSoundAsync(NotificationSound.ActionCompleted, taskSettings);
                            }
                            break;
                        }
                        catch (OperationCanceledException) when (recordForm?.RestartRequested == true)
                        {
                        }
                        finally
                        {
                            if (nativeRecorder != null)
                            {
                                await nativeRecorder.DisposeAsync();
                                nativeRecorder = null;
                            }
                            FileHelpers.DeleteFile(temporaryPath);
                        }
                        restarting = true;
                    }
                }
                catch (OperationCanceledException) when (recordForm?.Status is ScreenRecordingStatus.Aborted or ScreenRecordingStatus.Stopped)
                {
                    aborted = true;
                }
                catch (Exception exception)
                {
                    error = exception.Message;
                    DebugHelper.WriteException(exception);
                }
                finally
                {
                    if (nativeRecorder != null)
                    {
                        await nativeRecorder.DisposeAsync();
                        nativeRecorder = null;
                    }
                    if (!completed && !string.IsNullOrEmpty(temporaryPath))
                    {
                        FileHelpers.DeleteFile(temporaryPath);
                    }
                    if (recordForm != null)
                    {
                        recordForm.InvokeSafe(() =>
                        {
                            recordForm.CompleteRecording();
                            recordForm.Close();
                            recordForm.Dispose();
                            recordForm = null;
                        });
                    }
                }
            }).ContinueInCurrentContext(() =>
            {
                if (!string.IsNullOrEmpty(error))
                {
                    MessageBox.Show(error, ShareXResources.Name + " - Screen recording", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                if (!aborted && completed && File.Exists(path) && TaskHelpers.ShowAfterCaptureForm(taskSettings, out string customFileName, null, path))
                {
                    if (!string.IsNullOrEmpty(customFileName))
                    {
                        string originalName = Path.GetFileNameWithoutExtension(path);
                        if (!originalName.Equals(customFileName, StringComparison.OrdinalIgnoreCase))
                        {
                            path = FileHelpers.RenameFile(path, customFileName + Path.GetExtension(path));
                        }
                    }
                    TaskManager.Start(WorkerTask.CreateFileJobTask(path, metadata, taskSettings, customFileName));
                }
                IsRecording = false;
            });
        }

        private static bool RecordWithFFmpeg(string outputPath, TaskSettingsCapture settings, FFmpegOptions ffmpegOptions)
        {
            bool isGif = ffmpegOptions.IsVideoSourceSelected && ffmpegOptions.VideoCodec == FFmpegVideoCodec.gif;
            bool twoPass = settings.ScreenRecordTwoPassEncoding || (ffmpegOptions.IsVideoSourceSelected && ffmpegOptions.IsAnimatedImage);
            string workingFolder = Path.Combine(Path.GetDirectoryName(outputPath), $"recording-{Guid.NewGuid():N}");
            string segmentExtension = twoPass ? "mp4" : ffmpegOptions.Extension;
            float duration = recordForm.Duration;
            float remainingDuration = duration;
            int fps = isGif ? settings.GIFFPS : settings.ScreenRecordFPS;
            List<string> segments = new List<string>();

            Directory.CreateDirectory(workingFolder);

            try
            {
                while (recordForm.Status != ScreenRecordingStatus.Aborted)
                {
                    bool restarting = recordForm.RestartRequested;
                    if (restarting)
                    {
                        recordForm.InvokeSafe(recordForm.PrepareForRestart);
                        segments.Clear();
                        remainingDuration = duration;
                    }

                    recordForm.ChangeState(ScreenRecordState.BeforeStart);
                    if (recordForm.Status == ScreenRecordingStatus.Paused || (!settings.ScreenRecordAutoStart && !restarting))
                    {
                        recordForm.RecordResetEvent.WaitOne();
                    }
                    else if (settings.ScreenRecordStartDelay > 0)
                    {
                        int delay = checked((int)(settings.ScreenRecordStartDelay * 1000));
                        recordForm.InvokeSafe(() => recordForm.StartCountdown(delay));
                        recordForm.RecordResetEvent.WaitOne(delay);
                    }

                    if (recordForm.RestartRequested)
                    {
                        continue;
                    }

                    string segment = Path.Combine(workingFolder, $"part-{Guid.NewGuid():N}.{segmentExtension}");
                    ScreenRecordingOptions options = new ScreenRecordingOptions
                    {
                        IsRecording = true,
                        IsLossless = twoPass,
                        FFmpeg = ffmpegOptions,
                        FPS = fps,
                        Duration = remainingDuration,
                        OutputPath = segment,
                        DrawCursor = settings.ScreenRecordShowCursor
                    };

                    bool ready = false;
                    recordForm.InvokeSafe(() =>
                    {
                        if ((recordForm.Status is ScreenRecordingStatus.Waiting or ScreenRecordingStatus.Paused) && !recordForm.RestartRequested)
                        {
                            options.CaptureArea = recordForm.RecordingRegion;
                            recordForm.Duration = remainingDuration;
                            recordForm.ChangeState(ScreenRecordState.AfterStart);
                            ready = true;
                        }
                    });

                    if (!ready)
                    {
                        if (recordForm.RestartRequested)
                        {
                            continue;
                        }

                        break;
                    }

                    using FFmpegCLIManager recorder = new FFmpegCLIManager(ffmpegOptions.FFmpegPath);
                    recorder.EncodeStarted += () => recordForm.InvokeSafe(() =>
                    {
                        if (recordForm.Status == ScreenRecordingStatus.Working)
                        {
                            recordForm.ChangeState(ScreenRecordState.AfterRecordingStart);
                        }
                    });

                    bool recorded = RunFFmpeg(recorder, () => recorder.Run(options.GetFFmpegCommands()));
                    recordForm.ChangeState(ScreenRecordState.RecordingEnd);

                    if (recordForm.RestartRequested)
                    {
                        continue;
                    }

                    if (!recorded || recordForm.Status == ScreenRecordingStatus.Aborted)
                    {
                        return false;
                    }

                    if (!File.Exists(segment) || new FileInfo(segment).Length == 0)
                    {
                        throw new IOException(Resources.FFmpeg_FFmpeg_error);
                    }

                    segments.Add(segment);
                    if (recordForm.Status != ScreenRecordingStatus.Paused)
                    {
                        break;
                    }

                    if (duration > 0)
                    {
                        remainingDuration -= (float)recordForm.Timer.Elapsed.TotalSeconds;
                        if (remainingDuration < 0.05f)
                        {
                            break;
                        }
                    }
                }

                bool finish = false;
                recordForm.InvokeSafe(() =>
                {
                    if (segments.Count > 0 && recordForm.Status != ScreenRecordingStatus.Aborted && !recordForm.RestartRequested)
                    {
                        recordForm.CompleteRecording();
                        recordForm.ChangeState(ScreenRecordState.Encoding);
                        finish = true;
                    }
                });

                if (!finish)
                {
                    return false;
                }

                string input = segments[0];
                if (segments.Count > 1)
                {
                    input = Path.Combine(workingFolder, $"joined.{segmentExtension}");
                    using FFmpegCLIManager concat = new FFmpegCLIManager(ffmpegOptions.FFmpegPath);
                    string[] segmentNames = segments.Select(Path.GetFileName).ToArray();
                    if (!RunFFmpeg(concat, () => concat.ConcatenateVideos(segmentNames, input)) || concat.StopRequested)
                    {
                        return false;
                    }
                }

                if (recordForm.Status == ScreenRecordingStatus.Aborted)
                {
                    return false;
                }

                if (!twoPass)
                {
                    File.Move(input, outputPath);
                    return true;
                }

                using FFmpegCLIManager encoder = new FFmpegCLIManager(ffmpegOptions.FFmpegPath) { TrackEncodeProgress = true };
                encoder.EncodeProgressChanged += progress =>
                    recordForm.InvokeSafe(() => recordForm.ChangeStateProgress((int)Math.Clamp(progress, 0, 100)));

                string arguments = isGif ? GetFFmpegGIFArguments(input, outputPath, ffmpegOptions) :
                    new ScreenRecordingOptions
                    {
                        FFmpeg = ffmpegOptions,
                        FPS = fps,
                        InputPath = input,
                        OutputPath = outputPath
                    }.GetFFmpegArgs();

                if (!RunFFmpeg(encoder, () => encoder.Run(arguments)) || encoder.StopRequested)
                {
                    return false;
                }

                if (!File.Exists(outputPath) || new FileInfo(outputPath).Length == 0)
                {
                    throw new IOException(Resources.FFmpeg_FFmpeg_error);
                }

                return true;
            }
            finally
            {
                try
                {
                    Directory.Delete(workingFolder, true);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    DebugHelper.WriteException(e);
                }
            }
        }

        private static bool RunFFmpeg(FFmpegCLIManager ffmpeg, Func<bool> run)
        {
            if (recordForm.Status == ScreenRecordingStatus.Aborted)
            {
                return false;
            }

            ffmpeg.ProcessStarted += () => recordForm.InvokeSafe(() =>
            {
                ffmpegRecorder = ffmpeg;
                if (recordForm.Status == ScreenRecordingStatus.Aborted || recordForm.RestartRequested)
                {
                    ffmpeg.Close();
                }
            });

            bool success;
            try
            {
                success = run();
            }
            finally
            {
                recordForm.InvokeSafe(() => ffmpegRecorder = null);
            }

            if (!success && recordForm.Status != ScreenRecordingStatus.Aborted && !recordForm.RestartRequested)
            {
                OutputBox.Show(ffmpeg.Output.ToString(), Resources.FFmpeg_FFmpeg_error, true);
            }

            return success;
        }

        private static string GetFFmpegGIFArguments(string input, string output, FFmpegOptions options)
        {
            StringBuilder args = new StringBuilder();
            args.Append($"-i \"{input}\" ");
            args.Append($"-lavfi \"palettegen=stats_mode={options.GIFStatsMode}[palette],");
            args.Append($"[0:v][palette]paletteuse=dither={options.GIFDither}");

            if (options.GIFDither == FFmpegPaletteUseDither.bayer)
            {
                args.Append($":bayer_scale={options.GIFBayerScale}");
            }

            if (options.GIFStatsMode == FFmpegPaletteGenStatsMode.single)
            {
                args.Append(":new=1");
            }

            args.Append($"\" -y \"{output}\"");
            return args.ToString();
        }
    }
}
