// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.


// Crave & Co. food films: muted autoplay when visible, pause off-screen.
document.addEventListener("DOMContentLoaded", () => {
    const videos = document.querySelectorAll(".film-video");
    if (!videos.length) return;

    const startVideo = (video) => {
        video.muted = true;
        video.defaultMuted = true;
        video.playsInline = true;
        const playAttempt = video.play();

        if (playAttempt && typeof playAttempt.catch === "function") {
            playAttempt.catch(() => {
                const fallback = video.parentElement.querySelector(".film-play-fallback");
                if (fallback) fallback.hidden = false;
            });
        }
    };

    videos.forEach((video) => {
        const fallback = video.parentElement.querySelector(".film-play-fallback");

        video.addEventListener("playing", () => {
            if (fallback) fallback.hidden = true;
        });

        video.addEventListener("error", () => {
            if (fallback) {
                fallback.textContent = "Video unavailable";
                fallback.disabled = true;
                fallback.hidden = false;
            }
        });

        if (fallback) {
            fallback.addEventListener("click", () => {
                video.muted = true;
                video.play().catch(() => {
                    fallback.textContent = "Tap to retry";
                    fallback.hidden = false;
                });
            });
        }
    });

    if ("IntersectionObserver" in window) {
        const observer = new IntersectionObserver((entries) => {
            entries.forEach((entry) => {
                const video = entry.target;
                if (entry.isIntersecting) {
                    startVideo(video);
                } else {
                    video.pause();
                }
            });
        }, { threshold: 0.2, rootMargin: "80px 0px" });

        videos.forEach((video) => observer.observe(video));
    } else {
        videos.forEach(startVideo);
    }

    document.addEventListener("visibilitychange", () => {
        if (document.hidden) {
            videos.forEach((video) => video.pause());
        } else {
            videos.forEach((video) => {
                const rect = video.getBoundingClientRect();
                if (rect.bottom > 0 && rect.top < window.innerHeight) startVideo(video);
            });
        }
    });
});
