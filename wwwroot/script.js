  const apiBase = '';

function updateQualityOptions() {
  const format = document.getElementById('videoFormat').value;
  const quality = document.getElementById('videoQuality');
  const label = document.getElementById('qualityLabel');
  quality.innerHTML = '';

  if (format === 'audio') {
    label.textContent = 'Quality (kbps):';
    quality.innerHTML += '<option value="320">320kbps (Highest audio)</option>';
    quality.innerHTML += '<option value="160">160kbps</option>';
    quality.innerHTML += '<option value="128">128kbps</option>';
  } else {
    label.textContent = 'Quality (p):';
    quality.innerHTML += '<option value="4320">8K UHD (4320p)</option>';
    quality.innerHTML += '<option value="2160">4K UHD (2160p)</option>';
    quality.innerHTML += '<option value="1440">2K QHD (1440p)</option>';
    quality.innerHTML += '<option value="1080">Full HD (1080p)</option>';
    quality.innerHTML += '<option value="720">HD (720p)</option>';
    quality.innerHTML += '<option value="480">480p</option>';
    quality.innerHTML += '<option value="360">360p</option>';
  }
}

function updatePlaylistQualityOptions() {
  const format = document.getElementById('playlistFormat').value;
  const quality = document.getElementById('playlistQuality');
  const label = document.getElementById('playlistQualityLabel');
  quality.innerHTML = '';

  if (format === 'audio') {
    label.textContent = 'Quality (kbps):';
    quality.innerHTML += '<option value="320">320kbps (Highest audio)</option>';
    quality.innerHTML += '<option value="160">160kbps</option>';
    quality.innerHTML += '<option value="128">128kbps</option>';
  } else {
    label.textContent = 'Quality (p):';
    quality.innerHTML += '<option value="4320">8K UHD (4320p)</option>';
    quality.innerHTML += '<option value="2160">4K UHD (2160p)</option>';
    quality.innerHTML += '<option value="1440">2K QHD (1440p)</option>';
    quality.innerHTML += '<option value="1080">Full HD (1080p)</option>';
    quality.innerHTML += '<option value="720">HD (720p)</option>';
    quality.innerHTML += '<option value="480">480p</option>';
    quality.innerHTML += '<option value="360">360p</option>';
  }
}

window.onload = function () {
  updateQualityOptions();
  updatePlaylistQualityOptions();

  const videoForm = document.getElementById('videoForm');
  const playlistForm = document.getElementById('playlistForm');
  const showVideoBtn = document.getElementById('showVideoBtn');
  const showPlaylistBtn = document.getElementById('showPlaylistBtn');
  const downloadVideoBtn = document.getElementById('downloadVideoBtn');
  const downloadPlaylistBtn = document.getElementById('downloadPlaylistBtn');

  if (showVideoBtn && showPlaylistBtn) {
    showVideoBtn.addEventListener('click', () => {
      videoForm.style.display = '';
      playlistForm.style.display = 'none';
      showVideoBtn.classList.add('active');
      showPlaylistBtn.classList.remove('active');
      document.getElementById('result').textContent = '';
    });

    showPlaylistBtn.addEventListener('click', () => {
      videoForm.style.display = 'none';
      playlistForm.style.display = '';
      showPlaylistBtn.classList.add('active');
      showVideoBtn.classList.remove('active');
      document.getElementById('result').textContent = '';
    });
  }

  // Ensure buttons are enabled on load
  if (downloadVideoBtn) {
    downloadVideoBtn.disabled = false;
    downloadVideoBtn.textContent = 'Download Video';
  }
  if (downloadPlaylistBtn) {
    downloadPlaylistBtn.disabled = false;
    downloadPlaylistBtn.textContent = 'Download Playlist';
  }

  document.getElementById('videoForm').addEventListener('submit', async (e) => {
    e.preventDefault();

    // The Download Video onclick disables and changes text (already handled above),
    // but forcibly set in case of programmatic submit
  if (downloadVideoBtn) {
    downloadVideoBtn.disabled = true;
    downloadVideoBtn.style.pointerEvents = 'none';
    downloadVideoBtn.textContent = 'Downloading...';
  }
  if (downloadPlaylistBtn) {
    downloadPlaylistBtn.disabled = true;
    downloadPlaylistBtn.style.pointerEvents = 'none';
    downloadPlaylistBtn.textContent = 'Downloading...';
  }

    const videoUrl = document.getElementById('videoUrl').value.trim();
    const format = document.getElementById('videoFormat').value;
    const quality = document.getElementById('videoQuality')
      ? document.getElementById('videoQuality').value
      : '';
    const resultDiv = document.getElementById('result');

    if (!videoUrl) {
      resultDiv.textContent = 'Please enter a valid YouTube URL.';
    if (downloadVideoBtn) {
      downloadVideoBtn.disabled = false;
      downloadVideoBtn.style.pointerEvents = 'auto';
      downloadVideoBtn.textContent = 'Download Video';
    }
    if (downloadPlaylistBtn) {
      downloadPlaylistBtn.disabled = false;
      downloadPlaylistBtn.style.pointerEvents = 'auto';
      downloadPlaylistBtn.textContent = 'Download Playlist';
    }
      return;
    }

    resultDiv.textContent = 'Starting browser download...';

    // Direct browser download ONLY (no server-side save)
    const params = new URLSearchParams({
      videoUrl,
      format,
      quality: quality || ''
    });

    const downloadUrl = `/YoutubeDownload/download-video-file?${params.toString()}`;

    // Trigger browser-native download
    const link = document.createElement('a');
    link.href = downloadUrl;
    link.download = '';
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);

    resultDiv.textContent = 'Download started in browser.';
    setTimeout(() => {
      if (downloadVideoBtn) {
        downloadVideoBtn.disabled = false;
        downloadVideoBtn.textContent = 'Download Video';
      }
      if (downloadPlaylistBtn) {
        downloadPlaylistBtn.disabled = false;
        downloadPlaylistBtn.textContent = 'Download Playlist';
      }
    }, 500);
  });

  document.getElementById('playlistForm').addEventListener('submit', async (e) => {
    e.preventDefault();

    if (downloadVideoBtn) {
      downloadVideoBtn.disabled = true;
      downloadVideoBtn.textContent = 'Downloading...';
    }
    if (downloadPlaylistBtn) {
      downloadPlaylistBtn.disabled = true;
      downloadPlaylistBtn.textContent = 'Downloading...';
    }

    const playlistUrl = document.getElementById('playlistUrl').value.trim();
    const format = document.getElementById('playlistFormat').value;
    const quality = document.getElementById('playlistQuality').value;
    const resultDiv = document.getElementById('result');

    if (!playlistUrl) {
      resultDiv.textContent = 'Please enter a valid playlist URL.';
      if (downloadVideoBtn) {
        downloadVideoBtn.disabled = false;
        downloadVideoBtn.textContent = 'Download Video';
      }
      if (downloadPlaylistBtn) {
        downloadPlaylistBtn.disabled = false;
        downloadPlaylistBtn.textContent = 'Download Playlist';
      }
      return;
    }

    resultDiv.textContent = 'Starting browser downloads for playlist...';

    try {
      const resp = await fetch(`/YoutubeDownload/playlist-items?playlistUrl=${encodeURIComponent(playlistUrl)}`);
      if (!resp.ok) {
        const text = await resp.text();
        throw new Error(`API error ${resp.status}: ${text}`);
      }

      const data = await resp.json();
      const items = data.Items || data.items;

      if (!items || !Array.isArray(items)) {
        resultDiv.textContent = 'Playlist API returned no items field.';
        if (downloadVideoBtn) {
          downloadVideoBtn.disabled = false;
          downloadVideoBtn.textContent = 'Download Video';
        }
        if (downloadPlaylistBtn) {
          downloadPlaylistBtn.disabled = false;
          downloadPlaylistBtn.textContent = 'Download Playlist';
        }
        return;
      }

      if (items.length === 0) {
        resultDiv.textContent = 'Playlist has 0 videos.';
        if (downloadVideoBtn) {
          downloadVideoBtn.disabled = false;
          downloadVideoBtn.textContent = 'Download Video';
        }
        if (downloadPlaylistBtn) {
          downloadPlaylistBtn.disabled = false;
          downloadPlaylistBtn.textContent = 'Download Playlist';
        }
        return;
      }

      let startedCount = 0;
      let failMessages = [];
      let failCount = 0;
      for (let video of items) {
        const params = new URLSearchParams({
          videoUrl: video.VideoUrl || video.videoUrl,
          format,
          quality,
        });
        const downloadUrl = `/YoutubeDownload/download-video-file?${params.toString()}`;

        try {
          const resp = await fetch(downloadUrl);
          if (!resp.ok) {
            const text = await resp.text();
            failCount++;
            const failTitle = video.Title || video.title || 'Unknown Title';
            failMessages.push(
              `<div>${failTitle}</div>`
            );
            continue;
          }

          const link = document.createElement('a');
          link.href = downloadUrl;
          link.download = '';
          document.body.appendChild(link);
          link.click();
          document.body.removeChild(link);
          startedCount++;
        } catch (err) {
          failCount++;
          const errorTitle = video.Title || video.title || 'Unknown Title';
          failMessages.push(
            `<div>${errorTitle}</div>`
          );
        }
      }

      resultDiv.innerHTML = '';
      if (failMessages.length > 0) {
        resultDiv.innerHTML += `<div><b>Failed downloads (${failCount}):</b></div>`;
        for (const msg of failMessages) {
          resultDiv.innerHTML += msg;
        }
      }
      resultDiv.innerHTML += `<div><b>Successfully started downloads: ${startedCount}</b></div>`;
      resultDiv.innerHTML += `<div><b>Total videos in playlist: ${items.length}</b></div>`;

      setTimeout(() => {
        if (downloadVideoBtn) {
          downloadVideoBtn.disabled = false;
          downloadVideoBtn.textContent = 'Download Video';
        }
        if (downloadPlaylistBtn) {
          downloadPlaylistBtn.disabled = false;
          downloadPlaylistBtn.textContent = 'Download Playlist';
        }
      }, 700);
    } catch (err) {
      resultDiv.textContent = 'Error calling playlist-items: ' + err.message;
      if (downloadVideoBtn) {
        downloadVideoBtn.disabled = false;
        downloadVideoBtn.textContent = 'Download Video';
      }
      if (downloadPlaylistBtn) {
        downloadPlaylistBtn.disabled = false;
        downloadPlaylistBtn.textContent = 'Download Playlist';
      }
    }
  });
}

async function callApi(endpoint, body) {
  const response = await fetch(apiBase + endpoint, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json'
    },
    body: JSON.stringify(body)
  });

  if (!response.ok) {
    const text = await response.text();
    throw new Error(text || 'HTTP ' + response.status);
  }

  return response.json();
}
