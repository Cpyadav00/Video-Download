using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using YoutubeExplode;
using YoutubeExplode.Videos.Streams;
using YoutubeExplode.Playlists;
using YoutubeExplode.Common;

namespace VideoDownloaderApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class YoutubeDownloadController : ControllerBase
    {
        private readonly YoutubeClient _youtubeClient;

        public YoutubeDownloadController()
        {
            _youtubeClient = new YoutubeClient();
        }

        public class DownloadRequest
        {
            public string? VideoUrl { get; set; }
            public string? Format { get; set; } // "video" or "audio"
            public string? Quality { get; set; } // e.g. "720", "1080", "128" (audio kbps)
        }

        public class PlaylistDownloadRequest
        {
            public string? PlaylistUrl { get; set; }
            public string? Format { get; set; } // "video" or "audio"
            public string? Quality { get; set; } // resolution or kbps
        }

        [HttpGet("download-video-file")]
        public async Task<IActionResult> DownloadVideoFile([FromQuery] string videoUrl, [FromQuery] string? format = "video", [FromQuery] string? quality = null)
        {
            if (string.IsNullOrEmpty(videoUrl))
                return BadRequest("videoUrl required.");

            try
            {
                var video = await _youtubeClient.Videos.GetAsync(videoUrl);
                var streamManifest = await _youtubeClient.Videos.Streams.GetManifestAsync(video.Id);

                string extension, fileName;
                IStreamInfo? streamInfo;

                if (format == "audio")
                {
                    var audioStreams = streamManifest.GetAudioOnlyStreams();
                    if (!string.IsNullOrEmpty(quality))
                    {
                        streamInfo = audioStreams
                            .Where(s => s.Bitrate.KiloBitsPerSecond.ToString().StartsWith(quality))
                            .OrderByDescending(s => s.Bitrate)
                            .FirstOrDefault();
                    }
                    else
                    {
                        streamInfo = audioStreams.GetWithHighestBitrate();
                    }
                    extension = "mp3";
                }
                else
                {
                    var muxedStreams = streamManifest.GetMuxedStreams();
                    var videoOnlyStreams = streamManifest.GetVideoOnlyStreams();

                    MuxedStreamInfo? muxed = null;
                    if (!string.IsNullOrEmpty(quality))
                    {
                        muxed = muxedStreams
                            .Where(s => s.VideoQuality.Label.Contains(quality))
                            .OrderByDescending(s => s.VideoQuality.MaxHeight)
                            .FirstOrDefault();
                        if (muxed != null)
                            streamInfo = muxed;
                        else
                            streamInfo = videoOnlyStreams
                                .Where(s => s.VideoQuality.Label.Contains(quality))
                                .OrderByDescending(s => s.VideoQuality.MaxHeight)
                                .FirstOrDefault();
                    }
                    else
                    {
                        muxed = muxedStreams.OrderByDescending(s => s.VideoQuality.MaxHeight).FirstOrDefault();
                        if (muxed != null)
                            streamInfo = muxed;
                        else
                            streamInfo = videoOnlyStreams.OrderByDescending(s => s.VideoQuality.MaxHeight).FirstOrDefault();
                    }

                    if (streamInfo is MuxedStreamInfo ms) extension = ms.Container.Name;
                    else if (streamInfo is VideoOnlyStreamInfo vs) extension = vs.Container.Name;
                    else extension = "mp4";
                }

                if (streamInfo == null)
                    return BadRequest("No suitable stream found for selected quality/format");

                var safeTitle = string.Concat(video.Title.Split(Path.GetInvalidFileNameChars()));
                var qualityLabel = !string.IsNullOrEmpty(quality) ? $"_{quality}" : "";
                fileName = $"{safeTitle}{qualityLabel}.{extension}";

                var stream = await _youtubeClient.Videos.Streams.GetAsync(streamInfo);

                Response.Headers.Append("Content-Disposition", $"attachment; filename=\"{fileName}\"");
                string mimeType = (extension == "mp3" || extension == "m4a" || extension == "webm") ? "audio/mpeg"
                                  : (extension == "mp4" || extension == "mov" || extension == "mkv") ? "video/mp4"
                                  : "application/octet-stream";
                Response.ContentType = mimeType;

                await stream.CopyToAsync(Response.Body);
                return new EmptyResult();
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error streaming file: {ex.Message}");
            }
        }

        // New endpoint for playlist browser-based download support
        [HttpGet("playlist-items")]
        public async Task<IActionResult> GetPlaylistItems([FromQuery] string playlistUrl)
        {
            if (string.IsNullOrEmpty(playlistUrl))
                return BadRequest("PlaylistUrl is required.");

            try
            {
                // Ensure we are using the same ID resolution as the server-side downloader
                var playlistId = PlaylistId.Parse(playlistUrl);
                var videos = _youtubeClient.Playlists.GetVideosAsync(playlistId);

                var items = new List<object>();

                await foreach (var video in videos)
                {
                    // Build a canonical watch URL from the video id so it always works with download-video-file
                    string videoUrl = $"https://www.youtube.com/watch?v={video.Id}";

                    items.Add(new
                    {
                        Title = video.Title,
                        VideoUrl = videoUrl
                    });
                }

                return Ok(new { Items = items });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred retrieving playlist videos: {ex.Message}");
            }
        }

        // Legacy server-save endpoints are left intact below

        [HttpPost("download")]
        public async Task<IActionResult> DownloadVideo([FromBody] DownloadRequest request)
        {
            if (string.IsNullOrEmpty(request.VideoUrl))
                return BadRequest("VideoUrl is required.");

            try
            {
                var video = await _youtubeClient.Videos.GetAsync(request.VideoUrl);
                var streamManifest = await _youtubeClient.Videos.Streams.GetManifestAsync(video.Id);

                string filePath, extension;
                var projectFolder = Directory.GetCurrentDirectory();
                var downloadFolder = Path.Combine(projectFolder, "Downloads");
                IStreamInfo? streamInfo;

                if ((request.Format ?? "video") == "audio")
                {
                    var audioStreams = streamManifest.GetAudioOnlyStreams();

                    if (!string.IsNullOrEmpty(request.Quality))
                    {
                        streamInfo = audioStreams
                            .Where(s => s.Bitrate.KiloBitsPerSecond.ToString().StartsWith(request.Quality))
                            .OrderByDescending(s => s.Bitrate)
                            .FirstOrDefault();
                    }
                    else
                    {
                        streamInfo = audioStreams.GetWithHighestBitrate();
                    }

                    if (streamInfo == null)
                        return BadRequest("No suitable audio stream found for selected quality.");

                    extension = "mp3";
                    var safeTitle = string.Concat(video.Title.Split(Path.GetInvalidFileNameChars()));
                    var qualityLabel = !string.IsNullOrEmpty(request.Quality) ? $"_{request.Quality}" : "";
                    filePath = Path.Combine(downloadFolder, $"{safeTitle}{qualityLabel}.{extension}");

                    if (System.IO.File.Exists(filePath))
                    {
                        return Ok(new { Message = "Audio is already present in the folder.", FilePath = filePath });
                    }

                    await _youtubeClient.Videos.Streams.DownloadAsync(streamInfo, filePath);

                    return Ok(new { Message = "Audio (mp3) downloaded (container may not be pure MP3).", FilePath = filePath });
                }
                else
                {
                    var muxedStreams = streamManifest.GetMuxedStreams();
                    var videoOnlyStreams = streamManifest.GetVideoOnlyStreams();

                    MuxedStreamInfo? muxed = null;
                    if (!string.IsNullOrEmpty(request.Quality))
                    {
                        muxed = muxedStreams
                            .Where(s => s.VideoQuality.Label.Contains(request.Quality))
                            .OrderByDescending(s => s.VideoQuality.MaxHeight)
                            .FirstOrDefault();
                        if (muxed != null)
                            streamInfo = muxed;
                        else
                            streamInfo = videoOnlyStreams
                                .Where(s => s.VideoQuality.Label.Contains(request.Quality))
                                .OrderByDescending(s => s.VideoQuality.MaxHeight)
                                .FirstOrDefault();
                    }
                    else
                    {
                        muxed = muxedStreams.OrderByDescending(s => s.VideoQuality.MaxHeight).FirstOrDefault();
                        if (muxed != null)
                            streamInfo = muxed;
                        else
                            streamInfo = videoOnlyStreams.OrderByDescending(s => s.VideoQuality.MaxHeight).FirstOrDefault();
                    }

                    if (streamInfo == null)
                        return BadRequest("No suitable video stream found for selected quality.");

                    var safeTitle = string.Concat(video.Title.Split(Path.GetInvalidFileNameChars()));
                    var qualityLabel = !string.IsNullOrEmpty(request.Quality) ? $"_{request.Quality}" : "";
                    filePath = Path.Combine(downloadFolder, $"{safeTitle}{qualityLabel}.{(streamInfo is MuxedStreamInfo ms ? ms.Container.Name : (streamInfo is VideoOnlyStreamInfo vs ? vs.Container.Name : "mp4"))}");

                    if (System.IO.File.Exists(filePath))
                    {
                        return Ok(new { Message = "Video is already present in the folder.", FilePath = filePath });
                    }

                    await _youtubeClient.Videos.Streams.DownloadAsync(streamInfo, filePath);
                    return Ok(new { Message = "Video downloaded successfully.", FilePath = filePath });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred while downloading the video: {ex.Message}");
            }
        }

        [HttpPost("download-playlist")]
        public async Task<IActionResult> DownloadPlaylist([FromBody] PlaylistDownloadRequest request)
        {
            if (string.IsNullOrEmpty(request.PlaylistUrl))
                return BadRequest("PlaylistUrl is required.");

            try
            {
                var playlist = await _youtubeClient.Playlists.GetAsync(request.PlaylistUrl);
                var videos = _youtubeClient.Playlists.GetVideosAsync(playlist.Id);

                var projectFolder = Directory.GetCurrentDirectory();
                projectFolder = Path.Combine(projectFolder, "Playlists");
                var qualityLabel = !string.IsNullOrEmpty(request.Quality) ? $"_{request.Quality}" : "";
                var playlistFolder = Path.Combine(projectFolder, playlist.Title + qualityLabel);

                if (!Directory.Exists(playlistFolder))
                {
                    Directory.CreateDirectory(playlistFolder);
                }

                var statusMessages = new List<object>();

                await foreach (var video in videos)
                {
                    var streamManifest = await _youtubeClient.Videos.Streams.GetManifestAsync(video.Id);
                    string safeTitle = string.Concat(video.Title.Split(Path.GetInvalidFileNameChars()));

                    if ((request.Format ?? "video") == "audio")
                    {
                        var audioStreams = streamManifest.GetAudioOnlyStreams();
                        IStreamInfo? audioStream;

                        if (!string.IsNullOrEmpty(request.Quality))
                        {
                            audioStream = audioStreams
                                .Where(s => s.Bitrate.KiloBitsPerSecond >= int.Parse(request.Quality))
                                .OrderByDescending(s => s.Bitrate)
                                .FirstOrDefault();
                        }
                        else
                        {
                            audioStream = audioStreams.GetWithHighestBitrate();
                        }

                        var audioQualityLabel = !string.IsNullOrEmpty(request.Quality) ? $"_{request.Quality}" : "";
                        var audioFile = Path.Combine(
                            playlistFolder,
                            $"{safeTitle}{audioQualityLabel}.mp3"
                        );

                        if (audioStream == null)
                        {
                            statusMessages.Add(new { Title = video.Title, Status = "No suitable audio stream found.", FilePath = audioFile });
                            continue;
                        }

                        if (System.IO.File.Exists(audioFile))
                        {
                            statusMessages.Add(new { Title = video.Title, Status = "Audio already present in folder.", FilePath = audioFile });
                            continue;
                        }

                        try
                        {
                            await _youtubeClient.Videos.Streams.DownloadAsync(audioStream, audioFile);
                            statusMessages.Add(new { Title = video.Title, Status = "Audio downloaded.", FilePath = audioFile });
                        }
                        catch (Exception ex)
                        {
                            statusMessages.Add(new { Title = video.Title, Status = $"Download failed: {ex.Message}", FilePath = audioFile });
                        }
                    }
                    else
                    {
                        var muxedStreams = streamManifest.GetMuxedStreams();
                        var videoOnlyStreams = streamManifest.GetVideoOnlyStreams();

                        MuxedStreamInfo? muxed = null;
                        IStreamInfo? streamInfo = null;

                        if (!string.IsNullOrEmpty(request.Quality))
                        {
                            muxed = muxedStreams
                                .Where(s => s.VideoQuality.Label.Contains(request.Quality))
                                .OrderByDescending(s => s.VideoQuality.MaxHeight)
                                .FirstOrDefault();

                            if (muxed != null)
                                streamInfo = muxed;
                            else
                                streamInfo = videoOnlyStreams
                                    .Where(s => s.VideoQuality.Label.Contains(request.Quality))
                                    .OrderByDescending(s => s.VideoQuality.MaxHeight)
                                    .FirstOrDefault();
                        }
                        else
                        {
                            muxed = muxedStreams.OrderByDescending(s => s.VideoQuality.MaxHeight).FirstOrDefault();
                            if (muxed != null)
                                streamInfo = muxed;
                            else
                                streamInfo = videoOnlyStreams.OrderByDescending(s => s.VideoQuality.MaxHeight).FirstOrDefault();
                        }

                        var fileQualityLabel = !string.IsNullOrEmpty(request.Quality) ? $"_{request.Quality}" : "";
                        string videoFile = streamInfo != null
                            ? Path.Combine(playlistFolder, $"{safeTitle}{fileQualityLabel}.{(streamInfo is MuxedStreamInfo ms ? ms.Container.Name : (streamInfo is VideoOnlyStreamInfo vs ? vs.Container.Name : "mp4"))}")
                            : Path.Combine(playlistFolder, $"{safeTitle}{fileQualityLabel}");

                        if (streamInfo == null)
                        {
                            statusMessages.Add(new { Title = video.Title, Status = "No suitable video stream found.", FilePath = videoFile });
                            continue;
                        }

                        if (System.IO.File.Exists(videoFile))
                        {
                            statusMessages.Add(new { Title = video.Title, Status = "Video already present in folder.", FilePath = videoFile });
                            continue;
                        }

                        try
                        {
                            await _youtubeClient.Videos.Streams.DownloadAsync(streamInfo, videoFile);
                            statusMessages.Add(new { Title = video.Title, Status = "Video downloaded.", FilePath = videoFile });
                        }
                        catch (Exception ex)
                        {
                            statusMessages.Add(new { Title = video.Title, Status = $"Download failed: {ex.Message}", FilePath = videoFile });
                        }
                    }
                }

                return Ok(
                    new
                    {
                        Message = "Playlist processing completed.",
                        PlaylistFolder = playlistFolder,
                        VideoStatusList = statusMessages
                    }
                );
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred while downloading the playlist: {ex.Message}");
            }
        }
    }
}
