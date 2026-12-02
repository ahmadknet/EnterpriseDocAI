import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DocAiService, RagQueryResponse } from './docai.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <main style="max-width: 820px; margin: 2rem auto; font-family: system-ui, sans-serif;">
      <h1>EnterpriseDocAI (.NET 8 + Semantic Kernel)</h1>

      <section style="border: 1px solid #ddd; padding: 1rem; border-radius: 8px; margin-bottom: 1.5rem;">
        <h2>1. Ingest Knowledge Document</h2>
        <input [(ngModel)]="fileName" placeholder="Document name (e.g., policy.txt)" style="width: 100%; margin-bottom: 0.5rem; padding: 0.5rem;" />
        <textarea [(ngModel)]="docContent" rows="5" placeholder="Paste enterprise document text..." style="width: 100%; margin-bottom: 0.5rem; padding: 0.5rem;"></textarea>
        <button (click)="upload()">Upload & Index</button>
        <p *ngIf="uploadStatus">{{ uploadStatus }}</p>
      </section>

      <section style="border: 1px solid #ddd; padding: 1rem; border-radius: 8px;">
        <h2>2. Ask Grounded Question</h2>
        <input [(ngModel)]="question" placeholder="Ask a question about your uploaded documents..." style="width: 80%; padding: 0.5rem;" />
        <button (click)="ask()" style="padding: 0.5rem 1rem;">Ask</button>

        <div *ngIf="response" style="margin-top: 1rem;">
          <h3>Answer</h3>
          <p style="white-space: pre-wrap;">{{ response.answer }}</p>

          <h4>Citations</h4>
          <ul>
            <li *ngFor="let c of response.citations">
              <strong>{{ c.fileName }}</strong> (Chunk {{ c.chunkIndex }}, Score: {{ c.score }}): "{{ c.excerpt }}"
            </li>
          </ul>
        </div>
      </section>
    </main>
  `
})
export class AppComponent {
  private readonly docAi = inject(DocAiService);

  fileName = 'architecture-notes.txt';
  docContent = '';
  uploadStatus = '';
  question = '';
  response?: RagQueryResponse;

  upload(): void {
    this.uploadStatus = 'Uploading...';
    this.docAi.uploadDocument(this.fileName, this.docContent).subscribe({
      next: () => (this.uploadStatus = 'Queued and indexed!'),
      error: (err) => (this.uploadStatus = `Upload failed: ${err.message}`)
    });
  }

  ask(): void {
    this.docAi.askQuestion(this.question).subscribe({
      next: (res) => (this.response = res)
    });
  }
}
