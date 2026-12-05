// Documentation for client options:
// https://github.com/Studio-42/elFinder/wiki/Client-configuration-options
const disableContextMenu = ['hide'];
const contextMenu = elFinder.prototype._options.contextmenu;
contextMenu.navbar = contextMenu.navbar.filter(o => !disableContextMenu.includes(o));
contextMenu.cwd = contextMenu.cwd.filter(o => !disableContextMenu.includes(o));
contextMenu.files = contextMenu.files.filter(o => !disableContextMenu.includes(o));

//const appCmds = ['open', ...];
const appCmds = elFinder.prototype._options.commands;
elFinder.prototype.i18.en.messages.TextArea = "Edit";
elFinder.prototype.i18.en.messages.errNewNameSelection = 'Unable to create new file with name "$1"';

var disabled = ['chmod', 'editor', 'netmount', 'ping', 'help'];
$.each(disabled, function (i, cmd) {
    (idx = $.inArray(cmd, appCmds)) !== -1 && appCmds.splice(idx, 1);
});

var options = {
    url: '/api/files/connector', // Default (Local File System)
    baseUrl: '/lib/elfinder/',
    startPathHash: 'v1_',
    rememberLastDir: false, // Prevent elFinder saving in the Browser LocalStorage the last visited directory
    reloadClearHistory: true,
    commands: appCmds,
    contextmenu: contextMenu,
    //lang: 'en',
    requestType: 'post',
    //cssClass: 'elfinder-dialog-confirm',
    height: '600',
    uiOptions: { // UI buttons available to the user
        toolbar: [
            ['back', 'forward'],
            ['reload'],
            ['home', 'up'],
            ['mkdir', 'mkfile', 'upload'],
            ['open', 'download'],
            ['undo', 'redo'],
            ['info'],
            ['quicklook'],
            ['copy', 'cut', 'paste'],
            ['rm'],
            ['duplicate', 'rename', 'edit', 'resize'],
            ['selectall', 'selectnone', 'selectinvert'],
            ['view', 'sort'],
            ['preference'],
            ['fullscreen'],
            ['search']
        ]
    },
    //onlyMimes: ["image", "text/plain"] // Get files of requested mime types only
    soundPath: '/css/elfinder/sounds/',
    //  getFileCallback: function (file, elf) {
    //    // pass selected file data to our form
    //    var path = '/' + file.path.replace(/\\/g, '/');
    //    $('#ArticleImage').val(path);
    //    $('#thumb').attr('src', path);
    //    $('#fileModal').modal('toggle');
    //  }
};

$(document).ready(function () {
    $('#elfinder').elfinder(options).elfinder('instance');

     $.ajax({
         url: '/lib/elfinder/js/i18n/elfinder.uk.js',
         cache: true,
         dataType: 'script'
     }).done(function () {
         $('#elfinder').elfinder(options).elfinder('instance');
     });
});

// function getPreview(data) {
//   //alert("getPreview");
//   var path = data.value;
//   if (path != undefined) {
//     path = path.replace(/\\/g, "/");
//     if (!path.startsWith("/images")) {
//       path = "/images" + path;
//     }
//     //if ($('#ArticleImage').val() != path) {
//     $('#ArticleImage').val(path);
//     //}
//   }
//   $('#thumb').attr('src', path);
// };

function switchTheme(href) {
    $('link#elfinder-theme').attr('href', href);
}
