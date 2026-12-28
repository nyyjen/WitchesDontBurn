mergeInto(LibraryManager.library, {
    PatrolSync: function(phase, water, magic, calls, ready) {
        var controls = window.patrolTouch;
        return controls ? controls.sync(phase, water, magic, calls, ready) : -1;
    },
    PatrolAxis: function(index) {
        return window.patrolTouch.axes[index];
    },
    PatrolAim: function() {
        return window.patrolTouch.takeAim();
    }
});
