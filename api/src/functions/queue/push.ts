/* import { app } from '@azure/functions';
import { deliver } from '../../services/push-delivery';
import { PushEvent, queueName } from '../../services/push-events';

if (process.env.AzureWebJobsStorage) app.storageQueue('send_push', {
	queueName, connection: 'AzureWebJobsStorage',
	handler: async message => {
		try {
			await deliver((typeof message === 'string' ? JSON.parse(message) : message) as PushEvent);
		} catch {
			// Provider errors can contain private subscription URLs.
			throw new Error('Push delivery failed');
		}
	},
});
 */