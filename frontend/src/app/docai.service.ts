import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface SourceCitation {
  documentId: string;
  fileName: string;
  chunkIndex: number;
  score: number;
  excerpt: string;
}

export interface RagQueryResponse {
  answer: string;
  citations: SourceCitation[];
}

@Injectable({ providedIn: 'root' })
export class DocAiService {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = 'http://localhost:5000';

  uploadDocument(fileName: string, content: string, tenantId = 'default'): Observable<unknown> {
    return this.http.post(`${this.gatewayUrl}/api/documents/upload`, {
      fileName,
      content,
      tenantId
    });
  }

  askQuestion(question: string, tenantId = 'default'): Observable<RagQueryResponse> {
    return this.http.post<RagQueryResponse>(`${this.gatewayUrl}/api/rag/query`, {
      question,
      tenantId,
      topK: 4
    });
  }
}
