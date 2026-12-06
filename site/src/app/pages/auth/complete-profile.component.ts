import { AfterViewInit, Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { UserService } from '@gandogames/services';

@Component({
	selector: 'gg-complete-profile',
	imports: [FormsModule, TranslatePipe],
	template: `
		<dialog #dialog aria-labelledby="profile-title" (cancel)="$event.preventDefault()">
				<form (ngSubmit)="save()">
					<h1 id="profile-title">{{ 'AUTH.PROFILE_TITLE' | translate }}</h1>
					<label>{{ 'AUTH.USERNAME' | translate }}
						<input [(ngModel)]="name" name="name" maxlength="25" autocomplete="nickname" required />
					</label>
					@if (failed()) { <p role="alert">{{ 'AUTH.PROFILE_FAILED' | translate }}</p> }
					<button type="submit" [disabled]="saving() || name.trim().length < 3">{{ 'COMMON.SAVE' | translate }}</button>
				</form>
		</dialog>`,
	styles: [`
		dialog { margin: auto; width: min(28rem, 94vw); border: 0; border-radius: 1rem; }
		dialog::backdrop { background: #10172599; }
		form, label { display: grid; gap: .5rem; }
		form { padding: 1.5rem; gap: 1rem; color: var(--text); background: var(--bg-card); }
		input, button { padding: .7rem; font: inherit; border-radius: .5rem; }
		input { color: var(--text); background: var(--bg-surface); border: 1px solid var(--text-muted); }
		input:focus-visible { outline: 2px solid var(--accent); outline-offset: 2px; }
		button { background: var(--accent); color: var(--club-button-ink); }
		button:disabled { opacity: .5; }
	`],
})
export class CompleteProfileComponent implements AfterViewInit {
	private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

	public ngAfterViewInit(): void { this.dialog().nativeElement.showModal(); }

	private readonly auth = inject(UserService);
	private readonly player = this.auth.user()!.player;
	protected name = this.player.name === this.player.id ? '' : this.player.name;
	protected readonly saving = signal(false);
	protected readonly failed = signal(false);

	protected async save(): Promise<void> {
		const name = this.name.trim();
		if (this.saving() || name.length < 3 || name.length > 25) return;
		this.saving.set(true);
		this.failed.set(false);
		try { await this.auth.saveDisplayName(name); }
		catch { this.failed.set(true); }
		finally { this.saving.set(false); }
	}
}
