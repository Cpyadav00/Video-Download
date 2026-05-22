# YouTube Video / Playlist Downloader (ASP.NET Core Web API)

This project is a **.NET Web API + simple UI** application that allows you to:

- ✅ Download a single YouTube video (Video or Audio)
- ✅ Download an entire YouTube playlist
- ✅ Download directly in the browser (no server file save)
- ✅ Optionally download and save files on the server (legacy endpoints still supported)

---

# ✅ Current Architecture

The system now supports **two download modes**:

## 1️⃣ Browser Streaming Mode (UI Default)

Files are streamed directly to the browser.

- No permanent storage on server
- Multiple playlist downloads supported
- UI disables buttons during processing
- Proper error handling and reporting in UI

### Endpoints Used:

### 🔹 GET `/YoutubeDownload/download-video-file`

Streams a single video or audio file directly to the browser.

**Query Parameters:**
```
videoUrl=<youtube_url>
format=video|audio
quality=720|1080|128|320 etc.
```

This endpoint:
- Detects best stream based on format and quality
- Sets correct Content-Disposition header
- Forces browser download

---

### 🔹 GET `/YoutubeDownload/playlist-items`

Returns all videos inside a playlist for browser processing.

**Query Parameter:**
```
playlistUrl=<youtube_playlist_url>
```

**Response Example:**
```json
{
  "Items": [
    {
      "Title": "Video Title 1",
      "VideoUrl": "https://www.youtube.com/watch?v=abc123"
    },
    {
      "Title": "Video Title 2",
      "VideoUrl": "https://www.youtube.com/watch?v=def456"
    }
  ]
}
```

The frontend:
- Fetches this list
- Iterates each item
- Calls `download-video-file`
- Displays unavailable format messages in result area

---

## 2️⃣ Server Save Mode (Legacy – Available)


### 🔹 POST `/YoutubeDownload/download`

Downloads a single video or audio and saves it into:

```
/Downloads
```

### 🔹 POST `/YoutubeDownload/download-playlist`

Downloads an entire playlist and saves into:

```
/Playlists/<PlaylistName>
```

These are useful for:
- Archiving
- Backend-only usage
- API testing

---

# ✅ UI Behavior (Updated)

### ✔ Buttons Now:

- Are disabled during processing
- Show "Downloading..." while active
- Prevent multiple clicks
- Re-enable after operation completes
- Display errors in result section

### ✔ Playlist Behavior:

- Fetches playlist items first
- If unavailable format → shows message:
  ```
  <Video Title>: This video is not available in the requested format.
  ```
- Only valid streams are downloaded
- No `.txt` fallback downloads

---

# ✅ Quality Handling

### Video Mode:
- 4320p (8K)
- 2160p (4K)
- 1440p (2K)
- 1080p
- 720p
- 480p
- 360p

### Audio Mode:
- 320 kbps
- 160 kbps
- 128 kbps

---

# ✅ Folder Structure

```
Controllers/
    YoutubeDownloadController.cs

wwwroot/
    index.html
    script.js
    site.css

Downloads/           (Server-save single video)
Playlists/           (Server-save playlists)
```

---

# ✅ How To Run

```
dotnet run
```

Then open:

```
https://localhost:<port>
```

---

# ✅ Important Notes

- Audio downloads are container-renamed to `.mp3` (not true conversion).
- Some YouTube videos may:
  - Not support selected quality
  - Be private/unavailable
  - Fail streaming
- UI now reports these cases clearly.

---

# ✅ Current System Status

✔ Browser download works  
✔ Playlist browser download works  
✔ Server save endpoints preserved  
✔ Button disable logic implemented  
✔ Error handling improved  
✔ UI feedback enhanced  

---

If further enhancements are needed (progress bars, concurrency limits, FFmpeg conversion, background queue processing), the architecture now supports extension.


                              