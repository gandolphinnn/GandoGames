import { execSync } from 'node:child_process';
import { existsSync, readFileSync, writeFileSync } from 'node:fs';

const sample = new URL('../Api.Http/local.settings.sample.json', import.meta.url);
const target = new URL('../Api.Http/local.settings.json', import.meta.url);
const read = file => JSON.parse(readFileSync(file, 'utf8').replace(/^\uFEFF/, ''));

function fetchSecrets() {
	const defaults = read(sample);
	const settings = existsSync(target) ? read(target) : defaults;
	if (settings.IsEncrypted || !settings.Values) {
		throw new Error('Configurazione locale cifrata o non valida.');
	}

	const required = ['PLAYFAB_TITLE_ID', 'PLAYFAB_SECRET_KEY', 'AzureSignalRConnectionString'];
	const keys = [...required];
	const filter = keys.map(key => "name=='" + key + "'").join(' || ');
	const output = execSync(
		'az functionapp config appsettings list -g GandoGames -n GandoGamesApi --only-show-errors -o json --query "[?' + filter + '].{name:name,value:value}"',
		{ encoding: 'utf8', windowsHide: true, stdio: ['ignore', 'pipe', 'pipe'] }
	);
	const remote = new Map(JSON.parse(output).map(({ name, value }) => [name, value]));
	const missing = required.filter(key => !remote.get(key)?.trim());
	if (missing.length) {
		console.error('Impostazioni mancanti su Azure:', missing.join(', '));
		process.exitCode = 1;
		return;
	}

	const values = { ...defaults.Values, ...settings.Values };
	for (const key of keys) {
		if (remote.get(key)?.trim()) values[key] = remote.get(key);
	}
	values.FUNCTIONS_WORKER_RUNTIME = defaults.Values.FUNCTIONS_WORKER_RUNTIME;
	settings.Values = values;
	writeFileSync(target, JSON.stringify(settings, null, '\t') + '\n', { mode: 0o600 });
	console.log('Aggiornato api/Api.Http/local.settings.json da GandoGamesApi.');
}

try {
	fetchSecrets();
} catch {
	// Azure CLI errors can contain credentials. Never print the command output.
	console.error('Importazione fallita. Verifica az login, la sottoscrizione Azure e il file local.settings.json non cifrato.');
	process.exitCode = 1;
}
