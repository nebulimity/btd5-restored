// SPDX-License-Identifier: MIT
// 2dog: this file is part of https://2dog.dev

// 2dog: escape URL delimiters such as # in .NET resource names before fetch interprets them.
const encodeDotnetResourceUrl = (defaultUri, name) => {
	const uriName = encodeURI(name);
	const matchedName = defaultUri.includes(name) ? name : uriName;
	const nameIndex = defaultUri.lastIndexOf(matchedName);
	if (nameIndex < 0) {
		return defaultUri;
	}
	const encodedName = name.split('/').map(encodeURIComponent).join('/');
	return `${defaultUri.slice(0, nameIndex)}${encodedName}${defaultUri.slice(nameIndex + matchedName.length)}`;
};

// 2dog: wrap the .NET runtime module as Godot's Emscripten module.
const Godot = async (moduleConfig) => {
	// 2dog: let .NET configure wasm instantiation for JS imports, exports, and threads.
	delete moduleConfig['instantiateWasm'];

	// Depends on "dotnet.native.wasm" being in place of "godot.wasm".
	const loadPath = moduleConfig['locateFile']('dotnet.native.wasm');
	// Get preloaded wasm.
	let preloadedWasm = moduleConfig['getPreloadedWasm']();

	const perfMark = (name) => {
		if (typeof performance !== 'undefined') {
			performance.mark(name);
		}
	};

	// 2dog: the engine's preloader inflates precompressed binary resources and reports _framework progress.
	// 2dog: leave script resources as URLs for the runtime's import().
	const loadBinaryResource = moduleConfig['godotLoadResource'];

	// dynamic module import.
	perfMark('2dog:dotnet-import');
	const dotnetjs = await import('./_framework/dotnet.js');
	const dotnet = dotnetjs.dotnet;

	dotnet
		// Pass emscripten config.
		.withModuleConfig(moduleConfig)
		.withConfig({
			// 2dog: at least 8 workers, whatever the host asks for: fewer can hang startup on the engine's own threads.
			pthreadPoolInitialSize: Math.max(moduleConfig['emscriptenPoolSize'] || 0, 8),
			// 2dog: enable synchronous JS import and export calls with threads.
			jsThreadBlockingMode: 'ThrowWhenBlockingWait',
		})
		.withResourceLoader((_type, name, _defaultUri, _integrity, _behavior) => {
			if (name === 'dotnet.native.wasm') {
				if (preloadedWasm) {
					// 2dog: pass the preloaded wasm response to the Godot loader.
					const promise = Promise.resolve(preloadedWasm);
					preloadedWasm = null;
					return promise;
				}
				// 2dog: fall back to the resolved wasm path.
				return loadPath;
			}
			const resourceUrl = encodeDotnetResourceUrl(_defaultUri, name);
			if (loadBinaryResource && /\.(wasm|dat|pdb)$/.test(name)) {
				return loadBinaryResource(resourceUrl);
			}
			// 2dog: preserve default resource URLs unless their names need escaping.
			return resourceUrl === _defaultUri ? null : resourceUrl;
		});

	await dotnet.download();
	perfMark('2dog:dotnet-downloaded');
	const { setModuleImports, getAssemblyExports, getConfig, runMain, Module } = await dotnet.create();
	perfMark('2dog:dotnet-created');

	// 2dog: .NET 11 posts `run` to a worker created after startup before it listens, so the thread never starts
	// (dotnet/runtime#136492). Hold a new worker's messages until it has loaded.
	const pthreads = Module['PThread'];
	if (pthreads) {
		const loadWorker = pthreads['loadWasmModuleToWorker'];
		pthreads['loadWasmModuleToWorker'] = (worker) => {
			const loaded = loadWorker(worker);
			const original = Object.getOwnPropertyDescriptor(worker, 'postMessage');
			const post = worker.postMessage.bind(worker);
			const queue = [];
			const restore = () => {
				if (original) {
					Object.defineProperty(worker, 'postMessage', original);
				} else {
					delete worker.postMessage;
				}
			};
			worker.postMessage = (...args) => { queue.push(args); };
			return loaded.then((value) => {
				restore();
				for (const args of queue) {
					post(...args);
				}
				return value;
			}, (err) => {
				restore();
				throw err;
			});
		};
	}

	const dotnetConfig = getConfig();

	if (moduleConfig['godotSharpImports']) {
		const moduleImports = moduleConfig['godotSharpImports'];
		for (const moduleName of Object.keys(moduleImports)) {
			setModuleImports(moduleName, moduleImports[moduleName]);
		}
	}
	Module['getGodotSharpExports'] = getAssemblyExports.bind(null, dotnetConfig.mainAssemblyName);

	// 2dog: provide callMain for Godot when Emscripten omits it.
	Module.callMain = (args) => runMain(dotnetConfig.mainAssemblyName, args);
	return Module;
};

Godot['prepareWorkerWebGPU'] = async (module, canvas) => {
	const worker = Object.values(module['PThread']['pthreads']).find((thread) => thread['info']?.['isDeputy']);
	if (!worker || !canvas.transferControlToOffscreen) {
		throw new Error('The rendering worker or OffscreenCanvas is unavailable.');
	}
	const { port1, port2 } = new MessageChannel();
	const reply = () => new Promise((resolve, reject) => {
		port1.onmessage = ({ data }) => data === true ? resolve() : reject(new Error(data));
		port1.onmessageerror = () => reject(new Error('The WebGPU worker reply could not be read.'));
	});
	let workerFailed;
	const failed = new Promise((resolve, reject) => {
		workerFailed = () => reject(new Error('The WebGPU worker failed.'));
	});
	worker.addEventListener('error', workerFailed);
	try {
		const canvasToken = crypto.randomUUID();
		const canvasSelector = `[data-godot-webgpu="${canvasToken}"]`;
		const ready = reply();
		worker.postMessage({ 'godotWebGPU': port2, 'canvasSelector': canvasSelector }, [port2]);
		await Promise.race([ready, failed]);
		const offscreen = canvas.transferControlToOffscreen();
		// eslint-disable-next-line require-atomic-updates
		module['godotWebGPUSize'] = { width: offscreen.width, height: offscreen.height };
		canvas.setAttribute('data-godot-webgpu', canvasToken);
		// eslint-disable-next-line require-atomic-updates
		module['godotWebGPUCanvasSelector'] = canvasSelector;
		const attached = reply();
		port1.postMessage(offscreen, [offscreen]);
		await Promise.race([attached, failed]);
		const onPageHide = () => worker.postMessage({ 'godotWebGPUDestroy': true });
		globalThis.window?.addEventListener('pagehide', onPageHide, { once: true });
		return () => globalThis.window?.removeEventListener('pagehide', onPageHide);
	} catch (err) {
		port1.postMessage(null);
		throw err;
	} finally {
		worker.removeEventListener('error', workerFailed);
		port1.close();
	}
};

const Features = {
	/**
	 * Check whether WebGL is available. Optionally, specify a particular version of WebGL to check for.
	 *
	 * @param {number=} [majorVersion=1] The major WebGL version to check for.
	 * @returns {boolean} If the given major version of WebGL is available.
	 * @function Engine.isWebGLAvailable
	 */
	isWebGLAvailable: function (majorVersion = 1) {
		try {
			const canvas = /** @type {!HTMLCanvasElement} */ (document.createElement('canvas'));
			return !!canvas.getContext(['webgl', 'webgl2'][majorVersion - 1]);
		} catch (e) { /* Not available */ }
		return false;
	},

	/**
	 * Check whether the Fetch API available and supports streaming responses.
	 *
	 * @returns {boolean} If the Fetch API is available and supports streaming responses.
	 * @function Engine.isFetchAvailable
	 */
	isFetchAvailable: function () {
		return 'fetch' in window && 'Response' in window && 'body' in window.Response.prototype;
	},

	/**
	 * Check whether the engine is running in a Secure Context.
	 *
	 * @returns {boolean} If the engine is running in a Secure Context.
	 * @function Engine.isSecureContext
	 */
	isSecureContext: function () {
		return window['isSecureContext'] === true;
	},

	/**
	 * Check whether the engine is cross origin isolated.
	 * This value is dependent on Cross-Origin-Opener-Policy and Cross-Origin-Embedder-Policy headers sent by the server.
	 *
	 * @returns {boolean} If the engine is running in a Secure Context.
	 * @function Engine.isCrossOriginIsolated
	 */
	isCrossOriginIsolated: function () {
		return window['crossOriginIsolated'] === true;
	},

	/**
	 * Check whether SharedBufferArray is available.
	 *
	 * Most browsers require the page to be running in a secure context, and the
	 * the server to provide specific CORS headers for SharedArrayBuffer to be available.
	 *
	 * @returns {boolean} If SharedArrayBuffer is available.
	 * @function Engine.isSharedArrayBufferAvailable
	 */
	isSharedArrayBufferAvailable: function () {
		return 'SharedArrayBuffer' in window;
	},

	/**
	 * Check whether the AudioContext supports AudioWorkletNodes.
	 *
	 * @returns {boolean} If AudioWorkletNode is available.
	 * @function Engine.isAudioWorkletAvailable
	 */
	isAudioWorkletAvailable: function () {
		return 'AudioContext' in window && 'audioWorklet' in AudioContext.prototype;
	},

	/**
	 * Return an array of missing required features (as string).
	 *
	 * @returns {!Array<string>} A list of human-readable missing features.
	 * @function Engine.getMissingFeatures
	 * @param {{threads: (boolean|undefined), renderingDriver: (string|undefined)}=} supportedFeatures
	 */
	getMissingFeatures: function (supportedFeatures = {}) {
		const {
			// Quotes are needed for the Closure compiler.
			'threads': supportsThreads = true,
			// eslint-disable-next-line no-useless-rename
			'renderingDriver': renderingDriver = new InternalConfig().renderingDriver,
		} = supportedFeatures;

		const missing = [];
		// WebGPU device creation is checked during init; WebGL2 is only needed for Compatibility or fallback.
		const usesWebGPU = renderingDriver === 'webgpu';
		if (!(usesWebGPU && typeof navigator !== 'undefined' && navigator.gpu) && !Features.isWebGLAvailable(2)) {
			missing.push(`${usesWebGPU ? 'WebGPU or WebGL2' : 'WebGL2'} - Check web browser configuration and hardware support`);
		}
		if (!Features.isFetchAvailable()) {
			missing.push('Fetch - Check web browser version');
		}

		if (supportsThreads) {
			if (!Features.isSecureContext()) {
				missing.push('Secure Context - Check web server configuration (use HTTPS)');
			}
			if (!Features.isCrossOriginIsolated()) {
				missing.push('Cross-Origin Isolation - Check that the web server configuration sends the correct headers.');
			}
			if (!Features.isSharedArrayBufferAvailable()) {
				missing.push('SharedArrayBuffer - Check that the web server configuration sends the correct headers.');
			}
		}

		// Audio is normally optional since we have a dummy fallback.
		return missing;
	},
};

const Preloader = /** @constructor */ function () { // eslint-disable-line no-unused-vars
	function getTrackedResponse(response, load_status, onBytes) {
		function onloadprogress(reader, controller) {
			return reader.read().then(function (result) {
				if (load_status.done) {
					return Promise.resolve();
				}
				if (result.value) {
					controller.enqueue(result.value);
					load_status.loaded += result.value.length;
					if (onBytes) {
						onBytes(result.value.length);
					}
				}
				if (!result.done) {
					return onloadprogress(reader, controller);
				}
				load_status.done = true;
				return Promise.resolve();
			});
		}
		const reader = response.body.getReader();
		return new Response(new ReadableStream({
			start: function (controller) {
				onloadprogress(reader, controller).then(function () {
					controller.close();
				}, function (err) {
					controller.error(err);
				});
			},
		}), { headers: response.headers });
	}

	function loadFetch(file, tracker, fileSize, raw, compressedSuffix, onBytes) {
		tracker[file] = {
			total: fileSize || 0,
			loaded: 0,
			done: false,
		};
		function consume(response) {
			const tr = getTrackedResponse(response, tracker[file], onBytes);
			if (raw) {
				return Promise.resolve(tr);
			}
			return tr.arrayBuffer();
		}
		function plain() {
			return fetch(file).then(function (response) {
				if (!response.ok) {
					return Promise.reject(new Error(`Failed loading file '${file}'`));
				}
				return consume(response);
			});
		}
		// 2dog: try precompressed siblings for hosts without HTTP compression; fall back to plain files.
		// 2dog: count inflated bytes to match fileSizes.
		if (compressedSuffix && typeof DecompressionStream !== 'undefined') {
			return fetch(file + compressedSuffix).then(function (response) {
				// 2dog: SPA hosts answer a missing sibling with index.html.
				if (!response.ok || !response.body || (response.headers.get('Content-Type') || '').toLowerCase().startsWith('text/html')) {
					return plain();
				}
				// 2dog: a host that sends Content-Encoding has the browser inflate the body already.
				if (response.headers.get('Content-Encoding')) {
					return consume(response);
				}
				const inflated = consume(new Response(response.body.pipeThrough(new DecompressionStream('gzip'))));
				// 2dog: buffered loads retry the plain file when the body does not inflate; streamed ones report the error.
				if (raw) {
					return inflated;
				}
				return inflated.catch(function () {
					tracker[file].loaded = 0;
					return plain();
				});
			}, plain);
		}
		return plain();
	}

	function retry(func, attempts = 1) {
		function onerror(err) {
			if (attempts <= 1) {
				return Promise.reject(err);
			}
			return new Promise(function (resolve, reject) {
				setTimeout(function () {
					retry(func, attempts - 1).then(resolve).catch(reject);
				}, 1000);
			});
		}
		return func().catch(onerror);
	}

	const DOWNLOAD_ATTEMPTS_MAX = 4;
	const loadingFiles = {};
	const lastProgress = { loaded: 0, total: 0 };
	let progressFunc = null;

	const animateProgress = function () {
		let loaded = 0;
		let total = 0;
		let totalIsValid = true;
		let progressIsFinal = true;

		Object.keys(loadingFiles).forEach(function (file) {
			const stat = loadingFiles[file];
			if (!stat.done) {
				progressIsFinal = false;
			}
			if (!totalIsValid || stat.total === 0) {
				totalIsValid = false;
				total = 0;
			} else {
				total += stat.total;
			}
			loaded += stat.loaded;
		});
		if (loaded !== lastProgress.loaded || total !== lastProgress.total) {
			lastProgress.loaded = loaded;
			lastProgress.total = total;
			if (typeof progressFunc === 'function') {
				progressFunc(loaded, total);
			}
		}
		if (!progressIsFinal) {
			requestAnimationFrame(animateProgress);
		}
	};

	this.animateProgress = animateProgress;

	this.setProgressFunc = function (callback) {
		progressFunc = callback;
	};

	// 2dog: onBytes receives the size of each (inflated) chunk as it arrives.
	this.loadPromise = function (file, fileSize, raw = false, compressedSuffix = '', onBytes = null) {
		return retry(loadFetch.bind(null, file, loadingFiles, fileSize, raw, compressedSuffix, onBytes), DOWNLOAD_ATTEMPTS_MAX);
	};

	this.preloadedFiles = [];
	this.preload = function (pathOrBuffer, destPath, fileSize, compressedSuffix = '') {
		let buffer = null;
		if (typeof pathOrBuffer === 'string') {
			const me = this;
			return this.loadPromise(pathOrBuffer, fileSize, false, compressedSuffix).then(function (buf) {
				me.preloadedFiles.push({
					path: destPath || pathOrBuffer,
					buffer: buf,
				});
				return Promise.resolve();
			});
		} else if (pathOrBuffer instanceof ArrayBuffer) {
			buffer = new Uint8Array(pathOrBuffer);
		} else if (ArrayBuffer.isView(pathOrBuffer)) {
			buffer = new Uint8Array(pathOrBuffer.buffer);
		}
		if (buffer) {
			this.preloadedFiles.push({
				path: destPath,
				buffer: pathOrBuffer,
			});
			return Promise.resolve();
		}
		return Promise.reject(new Error('Invalid object for preloading'));
	};
};

/**
 * An object used to configure the Engine instance based on godot export options, and to override those in custom HTML
 * templates if needed.
 *
 * @header Engine configuration
 * @summary The Engine configuration object. This is just a typedef, create it like a regular object, e.g.:
 *
 * ``const MyConfig = { executable: 'godot', unloadAfterInit: false }``
 *
 * @typedef {!Object} EngineConfig
 */
const EngineConfig = {}; // eslint-disable-line no-unused-vars

/**
 * @struct
 * @constructor
 * @param {?EngineConfig} initConfig
 * @ignore
 */
const InternalConfig = function (initConfig) { // eslint-disable-line no-unused-vars
	const cfg = /** @lends {InternalConfig.prototype} */ {
		/**
		 * Whether to unload the engine automatically after the instance is initialized.
		 *
		 * @export
		 * @memberof EngineConfig
		 * @default
		 * @type {boolean}
		 */
		unloadAfterInit: true,
		/**
		 * The HTML DOM Canvas object to use.
		 *
		 * By default, the first canvas element in the document will be used is none is specified.
		 *
		 * @export
		 * @memberof EngineConfig
		 * @default
		 * @type {?HTMLCanvasElement}
		 */
		canvas: null,
		/**
		 * The name of the WASM file without the extension. (Set by Godot Editor export process).
		 *
		 * @export
		 * @memberof EngineConfig
		 * @default
		 * @type {string}
		 */
		executable: '',
		/**
		 * An alternative name for the game pck to load. The executable name is used otherwise.
		 *
		 * @export
		 * @memberof EngineConfig
		 * @default
		 * @type {?string}
		 */
		mainPack: null,
		/**
		 * Specify a language code to select the proper localization for the game.
		 *
		 * The browser locale will be used if none is specified. See complete list of
		 * :ref:`supported locales <doc_locales>`.
		 *
		 * @export
		 * @memberof EngineConfig
		 * @type {?string}
		 * @default
		 */
		locale: null,
		/**
		 * The canvas resize policy determines how the canvas should be resized by Godot.
		 *
		 * ``0`` means Godot won't do any resizing. This is useful if you want to control the canvas size from
		 * JavaScript code in your template.
		 *
		 * ``1`` means Godot will resize the canvas on start, and when changing window size via engine functions.
		 *
		 * ``2`` means Godot will adapt the canvas size to match the whole browser window.
		 *
		 * @export
		 * @memberof EngineConfig
		 * @type {number}
		 * @default
		 */
		canvasResizePolicy: 2,
		/**
		 * The arguments to be passed as command line arguments on startup.
		 *
		 * See :ref:`command line tutorial <doc_command_line_tutorial>`.
		 *
		 * **Note**: :js:meth:`startGame <Engine.prototype.startGame>` will always add the ``--main-pack`` argument.
		 *
		 * @export
		 * @memberof EngineConfig
		 * @type {!Array<string>}
		 * @default
		 */
		args: [],
		/**
		 * When enabled, the game canvas will automatically grab the focus when the engine starts.
		 *
		 * @export
		 * @memberof EngineConfig
		 * @type {boolean}
		 * @default
		 */
		focusCanvas: true,
		/**
		 * When enabled, this will turn on experimental virtual keyboard support on mobile.
		 *
		 * @export
		 * @memberof EngineConfig
		 * @type {boolean}
		 * @default
		 */
		experimentalVK: false,
		/**
		 * The progressive web app service worker to install.
		 *
		 * @export
		 * @memberof EngineConfig
		 * @default
		 * @type {string}
		 */
		serviceWorker: '',
		/**
		 * @ignore
		 * @export
		 * @type {!Array<string>}
		 */
		persistentPaths: ['/userfs'],
		/**
		 * @ignore
		 * @export
		 * @type {!Array<string>}
		 */
		gdextensionLibs: [],
		/**
		 * The rendering driver to use. Set by Godot export based on project settings.
		 *
		 * ``'webgpu'`` will automatically request a WebGPU device before engine init.
		 * If the browser cannot provide a device, startup falls back to WebGL 2.0
		 * with the Compatibility renderer. Builds without WebGPU support still reject it.
		 *
		 * ``'opengl3'`` (or empty) uses WebGL 2.0.
		 *
		 * @export
		 * @memberof EngineConfig
		 * @default
		 * @type {string}
		 */
		renderingDriver: 'opengl3',
		/**
		 * A pre-initialized WebGPU device to pass to the Emscripten module.
		 * Required for WebGPU rendering. Must be set before engine init.
		 * If not provided and ``renderingDriver`` is ``'webgpu'``, one will be
		 * requested automatically.
		 *
		 * @export
		 * @memberof EngineConfig
		 * @default
		 * @type {?GPUDevice}
		 */
		preinitializedWebGPUDevice: null,
		/**
		 * @ignore
		 * @export
		 * @type {!Object<string, number>}
		 */
		fileSizes: {},
		/**
		 * @ignore
		 * @export
		 * @type {number}
		 */
		emscriptenPoolSize: 8,
		/**
		 * @ignore
		 * @export
		 * @type {number}
		 */
		godotPoolSize: 4,
		/**
		 * A MessagePort used to send debug messages when using protocol messageport://
		 * @export
		 * @memberof EngineConfig
		 * @default
		 * @type {?MessagePort}
		 */
		debugPort: null,
		/**
		 * The Process ID assigned to this instance (useful for debugging).
		 * @memberof EngineConfig
		 * @export
		 * @default
		 * @type {number}
		 */
		pid: 0,
		/**
		 * Pass imports to dotnet.setModuleImports(key, value).
		 *
		 * @export
		 * @memberof EngineConfig
		 * @type {?Object}
		 * @default
		 */
		dotnetModuleImports: null,
		// 2dog: try precompressed siblings such as .gz and inflate them in-page; fall back to plain files.
		/**
		 * @export
		 * @memberof EngineConfig
		 * @type {string}
		 * @default
		 */
		precompressedSuffix: '',
		// 2dog: report cumulative .NET _framework download bytes separately from onProgress.
		/**
		 * @export
		 * @memberof EngineConfig
		 * @type {?function(number)}
		 * @default
		 */
		onDotnetProgress: null,
		/**
		 * A callback function for handling Godot's ``OS.execute`` calls.
		 *
		 * This is for example used in the Web Editor template to switch between Project Manager and editor, and for running the game.
		 *
		 * @callback EngineConfig.onExecute
		 * @param {string} path The path that Godot's wants executed.
		 * @param {!Array<string>} args The arguments of the "command" to execute.
		 */
		/**
		 * @ignore
		 * @export
		 * @type {?function(string, !Array<string>):?number}
		 */
		onExecute: null,
		/**
		 * A callback function for handling Godot's ``OS.kill`` calls.
		 *
		 * This is for example used in the Web Editor template to forcefully terminate a running game instance.
		 *
		 * @callback EngineConfig.onTerminatePID
		 * @param {number} pid The Process ID to terminate.
		 */
		/**
		 * @ignore
		 * @export
		 * @type {?function(number)}
		 */
		onTerminatePID: null,
		/**
		 * A callback function for being notified when the Godot instance quits.
		 *
		 * **Note**: This function will not be called if the engine crashes or become unresponsive.
		 *
		 * @callback EngineConfig.onExit
		 * @param {number} status_code The status code returned by Godot on exit.
		 */
		/**
		 * @ignore
		 * @export
		 * @type {?function(number)}
		 */
		onExit: null,
		/**
		 * A callback function for displaying download progress.
		 *
		 * The function is called once per frame while downloading files, so the usage of ``requestAnimationFrame()``
		 * is not necessary.
		 *
		 * If the callback function receives a total amount of bytes as 0, this means that it is impossible to calculate.
		 * Possible reasons include:
		 *
		 * -  Files are delivered with server-side chunked compression
		 * -  Files are delivered with server-side compression on Chromium
		 * -  Not all file downloads have started yet (usually on servers without multi-threading)
		 *
		 * @callback EngineConfig.onProgress
		 * @param {number} current The current amount of downloaded bytes so far.
		 * @param {number} total The total amount of bytes to be downloaded.
		 */
		/**
		 * @ignore
		 * @export
		 * @type {?function(number, number)}
		 */
		onProgress: null,
		/**
		 * A callback function for handling the standard output stream. This method should usually only be used in debug pages.
		 *
		 * By default, ``console.log()`` is used.
		 *
		 * @callback EngineConfig.onPrint
		 * @param {...*} [var_args] A variadic number of arguments to be printed.
		 */
		/**
		 * @ignore
		 * @export
		 * @type {?function(...*)}
		 */
		onPrint: function () {
			console.log.apply(console, Array.from(arguments)); // eslint-disable-line no-console
		},
		/**
		 * A callback function for handling the standard error stream. This method should usually only be used in debug pages.
		 *
		 * By default, ``console.error()`` is used.
		 *
		 * @callback EngineConfig.onPrintError
		 * @param {...*} [var_args] A variadic number of arguments to be printed as errors.
		*/
		/**
		 * @ignore
		 * @export
		 * @type {?function(...*)}
		 */
		onPrintError: function (var_args) {
			console.error.apply(console, Array.from(arguments)); // eslint-disable-line no-console
		},
	};

	/**
	 * @ignore
	 * @constructor
	 * @struct
	 * @param {?EngineConfig} opts
	 */
	function Config(opts) {
		this.update(opts);
	}

	Config.prototype = cfg;

	/**
	 * @ignore
	 * @param {?EngineConfig} opts
	 */
	Config.prototype.update = function (opts) {
		const config = opts || {};
		const me = this;
		Object.keys(cfg).forEach((key) => {
			/**
			 * @ignore
			 * @suppress {checkTypes}
			 */
			me[key] = typeof (config[key]) === 'undefined' ? me[key] : config[key];
		});
	};

	/**
	 * @ignore
	 * @param {string} loadPath
	 * @param {!Response} response
	 * @return {!Object}
	 */
	Config.prototype.getModuleConfig = function (loadPath, response) {
		const dirPath = loadPath.slice(0, loadPath.lastIndexOf('/') + 1);

		let r = response;
		const gdext = this.gdextensionLibs;
		// 2dog: .NET binaries load like the engine's own files (precompressed siblings, HTML fallback, progress).
		let loadDotnetResource = null;
		if (this.precompressedSuffix || this.onDotnetProgress) {
			const preloader = new Preloader();
			const suffix = this.precompressedSuffix;
			const onProgress = this.onDotnetProgress;
			let loaded = 0;
			const onBytes = onProgress
				? function (count) {
					loaded += count;
					onProgress(loaded);
				}
				: null;
			loadDotnetResource = function (url) {
				return preloader.loadPromise(url, 0, true, suffix, onBytes);
			};
		}
		return {
			'print': this.onPrint,
			'printErr': this.onPrintError,
			'thisProgram': this.executable,
			'noExitRuntime': false,
			'dynamicLibraries': [`${loadPath}.side.wasm`].concat(this.gdextensionLibs),
			'emscriptenPoolSize': this.emscriptenPoolSize,
			// WebGPU: pass pre-initialized device if provided (for emscripten_webgpu_get_device()).
			...(this.preinitializedWebGPUDevice ? { 'preinitializedWebGPUDevice': this.preinitializedWebGPUDevice } : {}),
			'instantiateWasm': function (imports, onSuccess) {
				function done(result) {
					onSuccess(result['instance'], result['module']);
				}
				if (typeof (WebAssembly.instantiateStreaming) !== 'undefined') {
					WebAssembly.instantiateStreaming(Promise.resolve(r), imports).then(done);
				} else {
					r.arrayBuffer().then(function (buffer) {
						WebAssembly.instantiate(buffer, imports).then(done);
					});
				}
				r = null;
				return {};
			},
			'locateFile': function (path) {
				if (path.startsWith('godot.')) {
					if (path.endsWith('.audio.worklet.js')) {
						return `${loadPath}.audio.worklet.js`;
					} else if (path.endsWith('.audio.position.worklet.js')) {
						return `${loadPath}.audio.position.worklet.js`;
					} else if (path.endsWith('.js')) {
						return `${loadPath}.js`;
					} else if (path in gdext) {
						return path;
					} else if (path.endsWith('.side.wasm')) {
						return `${loadPath}.side.wasm`;
					} else if (path.endsWith('.wasm')) {
						return `${loadPath}.wasm`;
					}
				}
				if (path.startsWith('dotnet.')) {
					if (path === 'dotnet.native.wasm') {
						return `${loadPath}.wasm`;
					}
					return `${dirPath}_framework/${path}`;
				}
				return path;
			},
			'getPreloadedWasm': function () {
				const tempResponse = r;
				r = null;
				return tempResponse;
			},
			'godotSharpImports': this.dotnetModuleImports,
			'godotLoadResource': loadDotnetResource,
		};
	};

	/**
	 * @ignore
	 * @param {function()} cleanup
	 * @return {!Object}
	 */
	Config.prototype.getGodotConfig = function (cleanup) {
		// Try to find a canvas
		if (!(this.canvas instanceof HTMLCanvasElement)) {
			const nodes = document.getElementsByTagName('canvas');
			if (nodes.length && nodes[0] instanceof HTMLCanvasElement) {
				const first = nodes[0];
				this.canvas = /** @type {!HTMLCanvasElement} */ (first);
			}
			if (!this.canvas) {
				throw new Error('No canvas found in page');
			}
		}
		// Canvas can grab focus on click, or key events won't work.
		if (this.canvas.tabIndex < 0) {
			this.canvas.tabIndex = 0;
		}

		// Browser locale, or custom one if defined.
		let locale = this.locale;
		if (!locale) {
			locale = navigator.languages ? navigator.languages[0] : navigator.language;
			locale = locale.split('.')[0];
		}
		locale = locale.replace('-', '_');
		const onExit = this.onExit;

		// Godot configuration.
		return {
			'pid': this.pid,
			'canvas': this.canvas,
			'canvasResizePolicy': this.canvasResizePolicy,
			'locale': locale,
			'virtualKeyboard': this.experimentalVK,
			'godotPoolSize': this.godotPoolSize,
			'focusCanvas': this.focusCanvas,
			'debugPort': this.debugPort,
			'onExecute': this.onExecute,
			'onTerminatePID': this.onTerminatePID,
			'onExit': function (p_code) {
				cleanup(); // We always need to call the cleanup callback to free memory.
				if (typeof (onExit) === 'function') {
					onExit(p_code);
				}
			},
		};
	};
	return new Config(initConfig);
};

// Two-sum as in scene_forward_*.glsl with DOUBLE_PRECISION_OPAQUE; keep in sync with the native check in
// rendering_device_driver_webgpu.cpp. Inputs are read at runtime so no compiler can fold them as constants.
const GODOT_DOUBLE_PRECISION_TEST_WGSL = `
@group(0) @binding(0) var<storage, read_write> data: array<f32, 7>;
fn opaque(x: f32) -> f32 { return bitcast<f32>(bitcast<u32>(x) | bitcast<u32>(data[4])); }
fn quick_two_sum(a: f32, b: f32, p: ptr<function, f32>) -> f32 { let s = opaque(a + b); *p = b - opaque(s - a); return s; }
fn two_sum(a: f32, b: f32, p: ptr<function, f32>) -> f32 {
	let s = opaque(a + b);
	let v = opaque(s - a);
	*p = opaque(a - opaque(s - v)) + opaque(b - v);
	return s;
}
@compute @workgroup_size(1) fn main() {
	var se: f32;
	var te: f32;
	var p: f32;
	var s = two_sum(data[0], data[2], &se);
	let t = two_sum(data[1], data[3], &te);
	se += t;
	s = quick_two_sum(s, se, &se);
	se += te;
	data[5] = quick_two_sum(s, se, &p);
	data[6] = p;
}`;
const GODOT_DOUBLE_PRECISION_TEST_INPUT = [1e7, 0.25, 0.3, 0.0078125, 0];
const GODOT_DOUBLE_PRECISION_TEST_ERROR = 'WebGPU on this adapter failed the double-precision self-test (its shader '
	+ 'compiler drops two-sum error terms). Use another rendering driver or a single-precision runtime.';

function godotCheckDoublePrecision(device) {
	const input = new Float32Array(GODOT_DOUBLE_PRECISION_TEST_INPUT.concat([0, 0]));
	const storage = device.createBuffer({ size: input.byteLength, usage: GPUBufferUsage.STORAGE | GPUBufferUsage.COPY_SRC | GPUBufferUsage.COPY_DST });
	const readback = device.createBuffer({ size: input.byteLength, usage: GPUBufferUsage.MAP_READ | GPUBufferUsage.COPY_DST });
	device.queue.writeBuffer(storage, 0, input);
	const pipeline = device.createComputePipeline({
		layout: 'auto',
		compute: { module: device.createShaderModule({ code: GODOT_DOUBLE_PRECISION_TEST_WGSL }), entryPoint: 'main' },
	});
	const encoder = device.createCommandEncoder();
	const pass = encoder.beginComputePass();
	pass.setPipeline(pipeline);
	pass.setBindGroup(0, device.createBindGroup({ layout: pipeline.getBindGroupLayout(0), entries: [{ binding: 0, resource: { buffer: storage } }] }));
	pass.dispatchWorkgroups(1);
	pass.end();
	encoder.copyBufferToBuffer(storage, 0, readback, 0, input.byteLength);
	device.queue.submit([encoder.finish()]);
	return readback.mapAsync(GPUMapMode.READ).then(function () {
		const output = new Float32Array(readback.getMappedRange());
		// A folded compiler drops the 0.3 that does not fit next to 1e7; a working one keeps the sum to ~1e-9.
		const error = output[5] + output[6] - (input[0] + input[1] + input[2] + input[3]);
		readback.unmap();
		readback.destroy();
		storage.destroy();
		if (!(Math.abs(error) < 1e-3)) {
			throw new Error(GODOT_DOUBLE_PRECISION_TEST_ERROR);
		}
	});
}

function godotRequestWebGPUDevice(adapterOptions, deviceDescriptor, doublePrecision) { // eslint-disable-line no-unused-vars
	if (typeof navigator === 'undefined' || !navigator.gpu) {
		return Promise.reject(new Error(
			'WebGPU is not supported in this browser.\n'
			+ 'Try using a recent version of Chrome, Edge, or Firefox.'
		));
	}
	return navigator.gpu.requestAdapter(adapterOptions || {
		powerPreference: 'high-performance',
	}).then(function (adapter) {
		if (!adapter) {
			return Promise.reject(new Error(
				'WebGPU adapter not found. Your GPU may not support WebGPU.'
			));
		}
		const desc = { ...deviceDescriptor };
		// Keep in sync with the native list in rendering_context_driver_webgpu_native.cpp.
		// Without the compression features, compressed textures are decompressed to RGBA8 on the CPU.
		const optionalFeatures = [
			'depth32float-stencil8',
			'float32-filterable',
			'float32-blendable',
			'texture-formats-tier1',
			'texture-formats-tier2',
			'rg11b10ufloat-renderable',
			'clip-distances',
			'dual-source-blending',
			'indirect-first-instance',
			'texture-compression-bc',
			'texture-compression-etc2',
			'texture-compression-astc',
		];
		const callerFeatures = Array.from(desc.requiredFeatures || []);
		desc.requiredFeatures = callerFeatures.concat(
			optionalFeatures.filter((feature) => adapter.features.has(feature) && !callerFeatures.includes(feature))
		);
		// Like the native backend, request every limit the adapter supports, preserving caller overrides.
		const limits = {};
		for (const key in adapter.limits) {
			if (adapter.limits[key] !== undefined) {
				limits[key] = adapter.limits[key];
			}
		}
		if (desc.requiredLimits) {
			for (const key of Object.keys(desc.requiredLimits)) {
				if (desc.requiredLimits[key] !== undefined) {
					limits[key] = desc.requiredLimits[key];
				}
			}
		}
		desc.requiredLimits = limits;
		return adapter.requestDevice(desc).then(function (device) {
			const adapterInfo = adapter.info || {};
			device['godotAdapterInfo'] = adapterInfo;
			const parts = [adapterInfo.vendor, adapterInfo.architecture, adapterInfo.device, adapterInfo.description].filter(Boolean);
			if (adapter.isFallbackAdapter || adapterInfo.isFallbackAdapter) {
				parts.push('fallback');
			}
			console.info(`[Godot] WebGPU adapter: ${parts.length ? parts.join(' / ') : 'unknown'}`); // eslint-disable-line no-console
			const hasWindowEvents = typeof window !== 'undefined' && typeof window.addEventListener === 'function';
			const onPageHide = function () {
				if (typeof device.destroy === 'function') {
					device.destroy();
				}
			};
			const removePageHide = function () {
				if (hasWindowEvents && typeof window.removeEventListener === 'function') {
					window.removeEventListener('pagehide', onPageHide);
				}
			};
			// Monitor device loss (non-blocking — just log) and drop the pagehide listener.
			device.lost.then(function (info) {
				removePageHide();
				const reason = info.reason || 'unknown';
				const msg = info.message || '';
				console.error(`[Godot] WebGPU device lost (reason: ${reason}): ${msg}`); // eslint-disable-line no-console
			});
			device.addEventListener('uncapturederror', function (event) {
				// Include the full error message — `event.error` alone only
				// serializes to the constructor name ("GPUValidationError"),
				// hiding the detail. `.message` contains the Dawn error text.
				const err = event.error;
				const kind = (err && err.constructor && err.constructor.name) || 'UnknownError';
				const msg = (err && err.message) ? err.message : String(err);
				console.error(`[Godot] WebGPU uncaptured error: ${kind}: ${msg}`); // eslint-disable-line no-console
			});
			if (hasWindowEvents) {
				window.addEventListener('pagehide', onPageHide, { once: true });
			}
			if (!doublePrecision) {
				return device;
			}
			return Promise.resolve().then(function () {
				return godotCheckDoublePrecision(device);
			}).then(function () {
				return device;
			}, function (err) {
				removePageHide();
				device.destroy();
				throw err;
			});
		});
	});
}

/**
 * Forces the WebGL 2 Compatibility renderer, dropping earlier renderer arguments but keeping user args after `--`.
 * @ignore
 * @param {!Array<string>} args
 * @return {!Array<string>}
 */
function webgpuFallbackArgs(args) {
	const kept = [];
	for (let i = 0; i < args.length; i++) {
		if (args[i] === '--' || args[i] === '++') {
			kept.push.apply(kept, args.slice(i));
			break;
		}
		if (args[i] === '--rendering-driver' || args[i] === '--rendering-method') {
			i++;
		} else {
			kept.push(args[i]);
		}
	}
	return ['--rendering-driver', 'opengl3', '--rendering-method', 'gl_compatibility'].concat(kept);
}

/**
 * Projects exported for the Web expose the :js:class:`Engine` class to the JavaScript environment, that allows
 * fine control over the engine's start-up process.
 *
 * This API is built in an asynchronous manner and requires basic understanding
 * of `Promises <https://developer.mozilla.org/en-US/docs/Web/JavaScript/Guide/Using_promises>`__.
 *
 * @module Engine
 * @header Web export JavaScript reference
 */
const Engine = (function () {
	const webgpuUnavailableReason = "";
	const doublePrecision = false;
	const workerWebGPU = false && typeof Godot['prepareWorkerWebGPU'] === 'function';
	const preloader = new Preloader();

	let loadPromise = null;
	let loadPath = '';
	let initPromise = null;

	/**
	 * @classdesc The ``Engine`` class provides methods for loading and starting exported projects on the Web. For default export
	 * settings, this is already part of the exported HTML page. To understand practical use of the ``Engine`` class,
	 * see :ref:`Custom HTML page for Web export <doc_customizing_html5_shell>`.
	 *
	 * @description Create a new Engine instance with the given configuration.
	 *
	 * @global
	 * @constructor
	 * @param {?EngineConfig} initConfig The initial config for this instance.
	 */
	function Engine(initConfig) { // eslint-disable-line no-shadow
		this.config = new InternalConfig(initConfig);
		this.rtenv = null;
	}

	/**
	 * Load the engine from the specified base path.
	 *
	 * @export
	 * @param {string} basePath Base path of the engine to load.
	 * @param {number=} [size=0] The file size if known.
	 * @return {!Promise} A Promise that resolves once the engine is loaded.
	 *
	 * @function Engine.load
	 */
	Engine.load = function (basePath, size, compressedSuffix) {
		if (loadPromise == null) {
			loadPath = basePath;
			if (typeof performance !== 'undefined') {
				performance.mark('2dog:wasm-fetch');
			}
			loadPromise = preloader.loadPromise(`${loadPath}.wasm`, size, true, compressedSuffix || '');
			requestAnimationFrame(preloader.animateProgress);
		}
		return loadPromise;
	};

	/**
	 * Unload the engine to free memory.
	 *
	 * This method will be called automatically depending on the configuration. See :js:attr:`unloadAfterInit`.
	 *
	 * @export
	 * @function Engine.unload
	 */
	Engine.unload = function () {
		loadPromise = null;
	};

	function selectArgsDriver(config) {
		const args = config.args;
		for (let i = 0; i + 1 < args.length; i++) {
			if (args[i] === '--' || args[i] === '++') {
				break;
			}
			if (args[i] === '--rendering-driver') {
				config.renderingDriver = args[++i];
			}
		}
	}

	/**
	 * Safe Engine constructor, creates a new prototype for every new instance to avoid prototype pollution.
	 * @ignore
	 * @constructor
	 */
	function SafeEngine(initConfig) {
		let webgpuFallback = false;
		const proto = /** @lends Engine.prototype */ {
			/**
			 * Initialize the engine instance. Optionally, pass the base path to the engine to load it,
			 * if it hasn't been loaded yet. See :js:meth:`Engine.load`.
			 *
			 * @export
			 * @param {string=} basePath Base path of the engine to load.
			 * @return {!Promise} A Promise that resolves once the engine is loaded and initialized.
			 */
			init: function (basePath) {
				if (initPromise) {
					return initPromise;
				}
				selectArgsDriver(this.config);
				if (this.config.renderingDriver === 'webgpu' && webgpuUnavailableReason) {
					return Promise.reject(new Error(webgpuUnavailableReason));
				}
				if (loadPromise == null) {
					if (!basePath) {
						initPromise = Promise.reject(new Error('A base path must be provided when calling `init` and the engine is not loaded.'));
						return initPromise;
					}
					Engine.load(basePath, this.config.fileSizes[`${basePath}.wasm`], this.config.precompressedSuffix);
				}
				const me = this;
				function doInit(promise) {
					// Care! Promise chaining is bogus with old emscripten versions.
					// This caused a regression with the Mono build (which uses an older emscripten version).
					// Make sure to test that when refactoring.
					return new Promise(function (resolve, reject) {
						promise.then(function (response) {
							const cloned = new Response(response.clone().body, { 'headers': [['content-type', 'application/wasm']] });
							Godot(me.config.getModuleConfig(loadPath, cloned)).then(function (module) {
								if (typeof performance !== 'undefined') {
									performance.mark('2dog:runtime-created');
								}
								const paths = me.config.persistentPaths;
								module['initFS'](paths).then(function (err) {
									if (typeof performance !== 'undefined') {
										performance.mark('2dog:fs-ready');
									}
									me.rtenv = module;
									if (me.config.unloadAfterInit) {
										Engine.unload();
									}
									resolve();
								});
							});
						});
					});
				}
				preloader.setProgressFunc(this.config.onProgress);
				if (me.config.renderingDriver === 'webgpu' && !me.config.preinitializedWebGPUDevice && !workerWebGPU) {
					initPromise = Engine.requestWebGPUDevice().then(function (device) {
						me.config.preinitializedWebGPUDevice = device;
						return doInit(loadPromise);
					}, function (err) {
						console.warn('WebGPU device unavailable; falling back to WebGL 2 Compatibility.', err); // eslint-disable-line no-console
						webgpuFallback = true;
						me.config.renderingDriver = 'opengl3';
						return doInit(loadPromise);
					});
				} else {
					initPromise = doInit(loadPromise);
				}
				return initPromise;
			},

			/**
			 * Load a file so it is available in the instance's file system once it runs. Must be called **before** starting the
			 * instance.
			 *
			 * If not provided, the ``path`` is derived from the URL of the loaded file.
			 *
			 * @param {string|!ArrayBuffer} file The file to preload.
			 *
			 * If a ``string`` the file will be loaded from that path.
			 *
			 * If an ``ArrayBuffer`` or a view on one, the buffer will used as the content of the file.
			 *
			 * @export
			 * @param {string=} path Path by which the file will be accessible. Required, if ``file`` is not a string.
			 * @return {!Promise} A Promise that resolves once the file is loaded.
			 */
			preloadFile: function (file, path) {
				const size = typeof (file) == 'string' ? this.config.fileSizes[file] : 0;
				return preloader.preload(file, path, size, this.config.precompressedSuffix);
			},

			/**
			 * Start the engine instance using the given override configuration (if any).
			 * :js:meth:`startGame <Engine.prototype.startGame>` can be used in typical cases instead.
			 *
			 * This will initialize the instance if it is not initialized. For manual initialization, see :js:meth:`init <Engine.prototype.init>`.
			 * The engine must be loaded beforehand.
			 *
			 * Fails if a canvas cannot be found on the page, or not specified in the configuration.
			 *
			 * @export
			 * @param {?EngineConfig} override An optional configuration override.
			 * @return {!Promise} A Promise that resolves once the engine started.
			 */
			start: function (override) {
				this.config.update(override);
				const me = this;
				let releaseWorkerWebGPU;
				return me.init().then(async function () {
					if (!me.rtenv) {
						return Promise.reject(new Error('The engine must be initialized before it can be started'));
					}
					selectArgsDriver(me.config);
					// 2dog: the device must exist before the runtime is created, so a late override cannot add one.
					if (me.config.renderingDriver === 'webgpu' && !workerWebGPU && !webgpuFallback && !me.config.preinitializedWebGPUDevice) {
						return Promise.reject(new Error('WebGPU must be selected before init; set renderingDriver in the Engine constructor.'));
					}
					const config = me.config.getGodotConfig(function () {
						releaseWorkerWebGPU?.();
						me.rtenv = null;
					});
					if (workerWebGPU && me.config.renderingDriver === 'webgpu' && !me.config.preinitializedWebGPUDevice) {
						try {
							releaseWorkerWebGPU = await Godot['prepareWorkerWebGPU'](me.rtenv, config['canvas']);
						} catch (err) {
							if (me.rtenv['godotWebGPUSize']) {
								throw err;
							}
							console.warn('WebGPU device unavailable; falling back to WebGL 2 Compatibility.', err); // eslint-disable-line no-console
							me.config.renderingDriver = 'opengl3';
							// eslint-disable-next-line require-atomic-updates
							webgpuFallback = true;
						}
					}
					if (webgpuFallback) {
						// Apply after start overrides too (e.g. the separate init/preload/start path).
						me.config.args = webgpuFallbackArgs(me.config.args);
					}
					// Godot configuration.
					me.rtenv['initConfig'](config);

					// Preload GDExtension libraries.
					if (me.config.gdextensionLibs.length > 0 && !me.rtenv['loadDynamicLibrary']) {
						return Promise.reject(new Error('GDExtension libraries are not supported by this engine version. '
							+ 'Enable "Extensions Support" for your export preset and/or build your custom template with "dlink_enabled=yes".'));
					}
					return new Promise(function (resolve, reject) {
						for (const file of preloader.preloadedFiles) {
							me.rtenv['copyToFS'](file.path, file.buffer);
						}
						preloader.preloadedFiles.length = 0; // Clear memory

						// 2dog: support custom asynchronous callMain implementations.
						if (typeof performance !== 'undefined') {
							performance.mark('2dog:call-main');
						}
						Promise.resolve().then(function () {
							return me.rtenv['callMain'](me.config.args);
						}).then(function () {
							initPromise = null;
							me.installServiceWorker();
							resolve();
						}, function (err) {
							initPromise = null;
							reject(err);
						});
					});
				}).catch(function (err) {
					releaseWorkerWebGPU?.();
					throw err;
				});
			},

			/**
			 * Start the game instance using the given configuration override (if any).
			 *
			 * This will initialize the instance if it is not initialized. For manual initialization, see :js:meth:`init <Engine.prototype.init>`.
			 *
			 * This will load the engine if it is not loaded, and preload the main pck.
			 *
			 * This method expects the initial config (or the override) to have both the :js:attr:`executable` and :js:attr:`mainPack`
			 * properties set (normally done by the editor during export).
			 *
			 * @export
			 * @param {?EngineConfig} override An optional configuration override.
			 * @return {!Promise} A Promise that resolves once the game started.
			 */
			startGame: function (override) {
				this.config.update(override);
				// Add main-pack argument.
				const exe = this.config.executable;
				const pack = this.config.mainPack || `${exe}.pck`;
				this.config.args = ['--main-pack', pack].concat(this.config.args);
				// Start and init with execName as loadPath if not inited.
				const me = this;

				return Promise.all([
					me.init(exe),
					me.preloadFile(pack, pack),
				]).then(function () {
					return me.start.apply(me);
				});
			},

			/**
			 * Create a file at the specified ``path`` with the passed as ``buffer`` in the instance's file system.
			 *
			 * @export
			 * @param {string} path The location where the file will be created.
			 * @param {!ArrayBuffer} buffer The content of the file.
			 */
			copyToFS: function (path, buffer) {
				if (this.rtenv == null) {
					throw new Error('Engine must be inited before copying files');
				}
				this.rtenv['copyToFS'](path, buffer);
			},

			/**
			 * Request that the current instance quit.
			 *
			 * This is akin the user pressing the close button in the window manager, and will
			 * have no effect if the engine has crashed, or is stuck in a loop.
			 *
			 * @export
			 */
			requestQuit: function () {
				if (this.rtenv) {
					this.rtenv['request_quit']();
				}
			},

			/**
			 * Forcibly exit the current instance.
			 *
			 * This is akin to terminating the process on a regular OS, and *may* be able to terminate
			 * the engine and free resources even if the engine has crashed, or is stuck in a loop.
			 *
			 * @export
			 */
			forceQuit: function () {
				if (this.rtenv) {
					this.rtenv['force_quit']();
				}
			},

			/**
			 * Editor-Only.
			 *
			 * Adds a new EditorDebuggerSession connected via the given port.
			 *
			 * @export
			 * @param {!MessagePort} port The port used for the debugger session.
			 */
			addDebuggerSession: function (port) {
				if (this.rtenv) {
					this.rtenv['add_debugger_session'](port);
				}
			},

			/**
			 * Install the progressive-web app service worker.
			 *
			 * @export
			 * @return {!Promise} The service worker registration promise.
			 */
			installServiceWorker: function () {
				if (this.config.serviceWorker && 'serviceWorker' in navigator) {
					try {
						return navigator.serviceWorker.register(this.config.serviceWorker);
					} catch (e) {
						return Promise.reject(e);
					}
				}
				return Promise.resolve();
			},

			/**
			 * Get [JsExport] methods.
			 *
			 * @export
			 * @returns {Promise} The exports promise.
			 */
			getDotnetExports: function () {
				if (this.rtenv && this.rtenv['getGodotSharpExports']) {
					return this.rtenv['getGodotSharpExports']();
				}
				return Promise.resolve();
			},
		};

		Engine.prototype = proto;
		return new Engine(initConfig);
	}

	/**
	 * Request a WebGPU device from the browser. Returns a Promise that resolves
	 * to a ``GPUDevice``, or rejects if WebGPU is not available.
	 *
	 * This is called automatically by :js:meth:`startGame <Engine.prototype.startGame>`
	 * when ``renderingDriver`` is ``'webgpu'``.
	 *
	 * @param {Object=} adapterOptions Optional ``GPURequestAdapterOptions``.
	 * @param {Object=} deviceDescriptor Optional ``GPUDeviceDescriptor``.
	 * @returns {Promise<GPUDevice>} A promise resolving to the GPU device.
	 *
	 * @function Engine.requestWebGPUDevice
	 */
	Engine.requestWebGPUDevice = function (adapterOptions, deviceDescriptor) {
		if (webgpuUnavailableReason) {
			return Promise.reject(new Error(webgpuUnavailableReason));
		}
		return godotRequestWebGPUDevice(adapterOptions, deviceDescriptor, doublePrecision);
	};

	// Closure compiler exported static methods.
	SafeEngine['load'] = Engine.load;
	SafeEngine['unload'] = Engine.unload;
	SafeEngine['requestWebGPUDevice'] = Engine.requestWebGPUDevice;

	// Feature-detection utilities.
	SafeEngine['isWebGLAvailable'] = Features.isWebGLAvailable;
	SafeEngine['isFetchAvailable'] = Features.isFetchAvailable;
	SafeEngine['isSecureContext'] = Features.isSecureContext;
	SafeEngine['isCrossOriginIsolated'] = Features.isCrossOriginIsolated;
	SafeEngine['isSharedArrayBufferAvailable'] = Features.isSharedArrayBufferAvailable;
	SafeEngine['isAudioWorkletAvailable'] = Features.isAudioWorkletAvailable;
	SafeEngine['getMissingFeatures'] = Features.getMissingFeatures;

	// 2dog: this engine dispatches a '2dog:frame' event on the window for each of its first complete frames.
	SafeEngine['reportsFrames'] = true;

	return SafeEngine;
}());
if (typeof window !== 'undefined') {
	window['Engine'] = Engine;
}
