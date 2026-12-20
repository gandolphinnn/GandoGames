// Keep Angular's cache and SwPush handlers in the same worker.
importScripts('./ngsw-worker.js');

self.addEventListener('message', event => {
	if (event.data?.type === 'GG_PING') {
		event.source?.postMessage({ type: 'GG_READY' });
	}
});
