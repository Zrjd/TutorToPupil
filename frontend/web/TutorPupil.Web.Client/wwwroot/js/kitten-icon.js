(function () {
    var dotNet = null;
    var started = false;

    function notify() {
        if (dotNet) {
            dotNet.invokeMethodAsync("OnWindowActive").catch(function () { });
        }
    }

    function scheduleNotify() {
        window.clearTimeout(scheduleNotify.timer);
        scheduleNotify.timer = window.setTimeout(notify, 150);
    }

    window.kittenAppIcon = {
        applyMood: function (mood) {
            var link = document.getElementById("app-favicon");
            if (!link) return;

            var value = String(mood || "happy").toLowerCase();
            if (value !== "happy" && value !== "thoughtful" && value !== "sleeping") {
                value = "happy";
            }

            link.href = "icons/kitten-" + value + ".svg";
            link.type = "image/svg+xml";
        },
        init: function (reference) {
            dotNet = reference;
            if (started) return;
            started = true;

            document.addEventListener("visibilitychange", function () {
                if (!document.hidden) scheduleNotify();
            });
            window.addEventListener("focus", scheduleNotify);
            window.setInterval(function () {
                if (!document.hidden) notify();
            }, 15 * 60 * 1000);
        }
    };
})();
