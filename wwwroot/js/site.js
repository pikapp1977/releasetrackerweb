window.BlazorDownloadFile = function (fileName, contentType, base64Data) {
    var link = document.createElement('a');
    link.href = "data:" + contentType + ";base64," + base64Data;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
};

window.DownloadFile = function (fileName, base64Data) {
    var link = document.createElement('a');
    link.href = "data:application/pdf;base64," + base64Data;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
};

window.Confirm = function (message) {
    return confirm(message);
};
