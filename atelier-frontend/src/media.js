const modelBase = (process.env.REACT_APP_MODEL_BASE_URL || '/models').replace(/\/$/, '');

export function servicePreview(service) {
    return service.previewFile ? '/ui/preview/' + encodeURIComponent(service.previewFile) : null;
}

export function modelUrl(service) {
    return service.modelFile ? modelBase + '/' + encodeURIComponent(service.modelFile) : null;
}
