import os
import math
import pandas as pd
import numpy as np
from typing import Dict, List, Optional, Any, Union
from fastapi import FastAPI, HTTPException
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel, Field

app = FastAPI(
    title="FCM Preschool Clustering Microservice",
    description="Fuzzy C-Means 31-indicator developmental clustering for early childhood education",
    version="1.0.0"
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

BASE_DIR = os.path.dirname(os.path.abspath(__file__))
CENTERS_CSV = os.path.join(BASE_DIR, "cluster_centers_31d.csv")
CODEBOOK_CSV = os.path.join(BASE_DIR, "mapped_31_indicators_codebook.csv")

# Optimal FCM parameters discovered in hyperparameter gridsearch
M_FUZZINESS = 1.2
NUM_CLUSTERS = 4

# Load Centers Matrix (4 clusters x 31 features)
if not os.path.exists(CENTERS_CSV):
    raise FileNotFoundError(f"Missing required cluster centers file at {CENTERS_CSV}")

centers_df = pd.read_csv(CENTERS_CSV)
cluster_names = centers_df["cluster_name"].tolist()
feature_cols = [c for c in centers_df.columns if c != "cluster_name"]

# centers array shape: (4, 31)
CENTERS_MATRIX = centers_df[feature_cols].to_numpy(dtype=np.float64)

# Load codebook mapping for 5 domains
DOMAINS_MAP: Dict[str, str] = {}
if os.path.exists(CODEBOOK_CSV):
    codebook_df = pd.read_csv(CODEBOOK_CSV)
    for _, row in codebook_df.iterrows():
        DOMAINS_MAP[str(row["feature_name"])] = str(row["domain"])

DOMAIN_FEATURES: Dict[str, List[str]] = {
    "Thể chất": [f for f, d in DOMAINS_MAP.items() if d == "Thể chất"],
    "Nhận thức": [f for f, d in DOMAINS_MAP.items() if d == "Nhận thức"],
    "Ngôn ngữ": [f for f, d in DOMAINS_MAP.items() if d == "Ngôn ngữ"],
    "Tình cảm - Xã hội": [f for f, d in DOMAINS_MAP.items() if d == "Tình cảm - Xã hội"],
    "Thẩm mĩ": [f for f, d in DOMAINS_MAP.items() if d == "Thẩm mĩ"],
}

# Mapping of cluster indices to clean cluster IDs and names
CLUSTER_INFO = {
    1: {"id": 1, "name": "Cụm 1: Phát triển Vượt trội / Toàn diện", "tag": "Vượt trội"},
    2: {"id": 2, "name": "Cụm 2: Phát triển Đạt chuẩn / Khá", "tag": "Đạt chuẩn"},
    3: {"id": 3, "name": "Cụm 3: Phát triển Trung bình / Lệch pha", "tag": "Lệch pha"},
    4: {"id": 4, "name": "Cụm 4: Cần hỗ trợ can thiệp sớm", "tag": "Cần hỗ trợ"}
}

def map_row_to_cluster_id(row_idx: int, raw_name: str) -> int:
    # cluster_centers_31d.csv has:
    # Row 0: Cụm 2 (Đạt chuẩn)
    # Row 1: Cụm 1 (Vượt trội)
    # Row 2: Cụm 3 (Lệch pha)
    # Row 3: Cụm 4 (Cần hỗ trợ)
    name_clean = str(raw_name).lower()
    if "cụm 1" in name_clean or "vượt trội" in name_clean:
        return 1
    elif "cụm 2" in name_clean or "đạt chuẩn" in name_clean:
        return 2
    elif "cụm 3" in name_clean or "lệch pha" in name_clean:
        return 3
    elif "cụm 4" in name_clean or "cần hỗ trợ" in name_clean:
        return 4
    return row_idx + 1

ROW_TO_CLUSTER_MAP = [map_row_to_cluster_id(i, name) for i, name in enumerate(cluster_names)]

class SinglePredictRequest(BaseModel):
    child_id: Optional[str] = None
    features: Union[Dict[str, Optional[float]], List[float]]

class BatchPredictRequest(BaseModel):
    items: List[SinglePredictRequest]

def compute_fcm_inference(input_features: Union[Dict[str, Optional[float]], List[float]]) -> Dict[str, Any]:
    # 1. Prepare 31-dim vector with missing value handling
    vec = np.zeros(31, dtype=np.float64)
    features_dict: Dict[str, float] = {}

    if isinstance(input_features, list):
        for idx in range(31):
            val = input_features[idx] if idx < len(input_features) else None
            # Nếu chưa có chỉ số đánh giá, gán 0.0 (chưa đạt / chưa kiểm tra)
            cleaned_val = 0.0 if (val is None or np.isnan(val)) else float(val)
            cleaned_val = max(0.0, min(1.0, cleaned_val))
            vec[idx] = cleaned_val
            features_dict[feature_cols[idx]] = cleaned_val
    else:
        for idx, col in enumerate(feature_cols):
            val = input_features.get(col, None)
            cleaned_val = 0.0 if (val is None or val == "" or np.isnan(float(val))) else float(val)
            cleaned_val = max(0.0, min(1.0, cleaned_val))
            vec[idx] = cleaned_val
            features_dict[col] = cleaned_val

    # 2. Compute Euclidean distance to all 4 cluster centers
    diff = CENTERS_MATRIX - vec
    distances = np.linalg.norm(diff, axis=1) # shape: (4,)

    # 3. Compute Fuzzy Membership Degrees
    # u_ik = 1 / sum_j (d_ik / d_jk) ^ (2 / (m - 1))
    power = 2.0 / (M_FUZZINESS - 1.0) # 2.0 / 0.2 = 10.0
    memberships_by_row = np.zeros(NUM_CLUSTERS, dtype=np.float64)

    zero_indices = np.where(distances < 1e-9)[0]
    if len(zero_indices) > 0:
        for z in zero_indices:
            memberships_by_row[z] = 1.0 / len(zero_indices)
    else:
        for i in range(NUM_CLUSTERS):
            ratio = distances[i] / distances
            memberships_by_row[i] = 1.0 / np.sum(np.power(ratio, power))

    # Normalize membership to sum exactly 1.0
    total_mem = np.sum(memberships_by_row)
    if total_mem > 0:
        memberships_by_row = memberships_by_row / total_mem

    # Remap from raw row index to standardized Cluster 1, 2, 3, 4
    standardized_memberships = [0.0, 0.0, 0.0, 0.0]
    for row_idx, cluster_id in enumerate(ROW_TO_CLUSTER_MAP):
        standardized_memberships[cluster_id - 1] = float(round(memberships_by_row[row_idx], 4))

    # Determine winning cluster purely from Fuzzy C-Means membership degrees
    best_cluster_id = int(np.argmax(standardized_memberships) + 1)
    cluster_meta = CLUSTER_INFO[best_cluster_id]

    # 4. Calculate radar scores across 5 domains
    radar_scores: Dict[str, float] = {}
    for domain_name, f_list in DOMAIN_FEATURES.items():
        if f_list:
            domain_vals = [features_dict.get(f, 0.0) for f in f_list]
            radar_scores[domain_name] = float(round(np.mean(domain_vals), 3))
        else:
            radar_scores[domain_name] = 0.0

    return {
        "cluster_id": cluster_meta["id"],
        "cluster_name": cluster_meta["name"],
        "cluster_tag": cluster_meta["tag"],
        "memberships": standardized_memberships, # [u1, u2, u3, u4]
        "radar_scores": radar_scores,
        "features_snapshot": features_dict
    }

@app.get("/health")
def health_check():
    return {
        "status": "healthy",
        "service": "fcm-preschool-clusterer",
        "clusters_loaded": len(cluster_names),
        "fuzziness_m": M_FUZZINESS,
        "indicators_count": len(feature_cols)
    }

@app.get("/api/v1/fcm/indicators")
def get_indicators_list():
    return {
        "count": len(feature_cols),
        "features": feature_cols,
        "domain_mapping": DOMAINS_MAP
    }

@app.post("/api/v1/fcm/predict")
def predict_single(req: SinglePredictRequest):
    try:
        result = compute_fcm_inference(req.features)
        if req.child_id:
            result["child_id"] = req.child_id
        return result
    except Exception as ex:
        raise HTTPException(status_code=500, detail=str(ex))

@app.post("/api/v1/fcm/batch-predict")
def predict_batch(req: BatchPredictRequest):
    try:
        results = []
        for item in req.items:
            res = compute_fcm_inference(item.features)
            if item.child_id:
                res["child_id"] = item.child_id
            results.append(res)
        return {"count": len(results), "items": results}
    except Exception as ex:
        raise HTTPException(status_code=500, detail=str(ex))

if __name__ == "__main__":
    import uvicorn
    uvicorn.run("main:app", host="0.0.0.0", port=8008, reload=False)
