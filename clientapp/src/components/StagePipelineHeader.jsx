import React from 'react';
import { VELOCA_STAGES } from '../config/moduleSchemas.js';

export function StagePipelineHeader({ moduleKey, stageId, onNavigate }) {
  const stage = VELOCA_STAGES.find((s) => s.id === stageId || s.subTabs.some((t) => t.key === moduleKey));
  if (!stage) return null;

  return (
    <div className="mv-stage-card">
      <div className="mv-stage-top">
        <div className="mv-stage-meta">
          <span className="mv-stage-pill">Bước B{stage.stepNo} / {VELOCA_STAGES.length}</span>
          <span className="mv-stage-role">{stage.role}</span>
          <span className="mv-stage-title">{stage.title}</span>
        </div>
        <button
          type="button"
          className="vc-btn mv-btn-sm"
          onClick={() => onNavigate?.('dashboard')}
        >
          ← Tổng quan 8 Bước
        </button>
      </div>

      <div className="mv-subtab-strip" role="tablist" aria-label="Phân hệ trong bước quy trình">
        {stage.subTabs.map((tab) => {
          const active = tab.key === moduleKey;
          return (
            <button
              key={tab.key}
              type="button"
              role="tab"
              aria-selected={active}
              className={`mv-subtab-btn ${active ? 'active' : ''}`}
              onClick={() => onNavigate?.(tab.key)}
            >
              {tab.label}
            </button>
          );
        })}
      </div>
    </div>
  );
}
