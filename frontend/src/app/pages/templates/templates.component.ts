import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { Template } from '../../core/models';

@Component({
  selector: 'app-templates',
  imports: [RouterLink],
  templateUrl: './templates.component.html',
  styleUrl: './templates.component.scss'
})
export class TemplatesComponent implements OnInit {
  private readonly api = inject(ApiService);
  readonly templates = signal<Template[]>([]);

  ngOnInit(): void {
    this.api.templates(true).subscribe((templates) => this.templates.set(templates));
  }

  deactivate(id: string): void {
    this.api.deactivateTemplate(id).subscribe(() => {
      this.api.templates(true).subscribe((templates) => this.templates.set(templates));
    });
  }
}
