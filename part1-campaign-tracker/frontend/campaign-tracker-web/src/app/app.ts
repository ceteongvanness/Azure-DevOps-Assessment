import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  private readonly router = inject(Router);

  protected openCampaign(rawId: string): void {
    const id = Number(rawId);
    if (Number.isInteger(id) && id > 0) {
      this.router.navigate(['/campaigns', id]);
    }
  }
}
