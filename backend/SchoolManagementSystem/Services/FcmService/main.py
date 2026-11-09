import os
import math
import pandas as pd
import numpy as np
from typing import Dict, List, Optional, Any, Union
from fastapi import FastAPI, HTTPException
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel, Field

app = FastAPI(
    title="FCM Preschool Developmental Clustering Microservice",
    description="Fuzzy C-Means 5-domain developmental clustering for early childhood education",
    version="2.0.0"
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

BASE_DIR = os.path.dirname(os.path.abspath(__file__))
CENTERS_5D_CSV = os.path.join(BASE_DIR, "cluster_centers_5d.csv")
CODEBOOK_CSV = os.path.join(BASE_DIR, "mapped_31_indicators_codebook.csv")

# Optimal FCM parameters discovered in hyperparameter gridsearch
M_FUZZINESS = 1.2
NUM_CLUSTERS = 4
DOMAIN_KEYS = ["TheChat", "NhanThuc", "NgonNgu", "TinhCamXaHoi", "ThamMy"]
DOMAIN_DISPLAY = {
    "TheChat": "Thể chất",
    "NhanThuc": "Nhận thức",
    "NgonNgu": "Ngôn ngữ",
    "TinhCamXaHoi": "Tình cảm - Xã hội",
    "ThamMy": "Thẩm mỹ"
}

# Load Centers Matrix (4 clusters x 5 features)
if not os.path.exists(CENTERS_5D_CSV):
    raise FileNotFoundError(f"Missing required cluster centers file at {CENTERS_5D_CSV}")

centers_df = pd.read_csv(CENTERS_5D_CSV)
cluster_names = centers_df["cluster_name"].tolist()

# centers array shape: (4, 5)
CENTERS_MATRIX = centers_df[DOMAIN_KEYS].to_numpy(dtype=np.float64)

# Load codebook mapping for 31 indicators to 5 domains (for initial admission questionnaires)
DOMAINS_MAP: Dict[str, str] = {}
INDICATOR_DOMAINS: Dict[str, str] = {} # feature_name -> DomainKey
if os.path.exists(CODEBOOK_CSV):
    try:
        codebook_df = pd.read_csv(CODEBOOK_CSV)
        for _, row in codebook_df.iterrows():
            feat = str(row["feature_name"])
            dom = str(row["domain"]).lower()
            DOMAINS_MAP[feat] = str(row["domain"])
            if "thể chất" in dom or "phys" in feat:
                INDICATOR_DOMAINS[feat] = "TheChat"
            elif "nhận thức" in dom or "cog" in feat:
                INDICATOR_DOMAINS[feat] = "NhanThuc"
            elif "ngôn ngữ" in dom or "lang" in feat:
                INDICATOR_DOMAINS[feat] = "NgonNgu"
            elif "tình cảm" in dom or "xã hội" in dom or "soc" in feat:
                INDICATOR_DOMAINS[feat] = "TinhCamXaHoi"
            elif "thẩm mĩ" in dom or "thẩm mỹ" in dom or "aes" in feat:
                INDICATOR_DOMAINS[feat] = "ThamMy"
    except Exception as ex:
        print(f"Warning reading codebook: {ex}")

# Standardized Cluster Metadata
CLUSTER_INFO = {
    1: {"id": 1, "name": "Cụm 1: Phát triển Toàn diện / Vượt trội", "tag": "Vượt trội"},
    2: {"id": 2, "name": "Cụm 2: Phát triển Đạt chuẩn / Vững vàng", "tag": "Đạt chuẩn"},
    3: {"id": 3, "name": "Cụm 3: Phát triển Không đồng đều / Lệch pha", "tag": "Lệch pha"},
    4: {"id": 4, "name": "Cụm 4: Có nguy cơ chậm phát triển / Cần hỗ trợ can thiệp sớm", "tag": "Cần hỗ trợ"}
}

class SinglePredictRequest(BaseModel):
    child_id: Optional[str] = None
    features: Union[Dict[str, Optional[float]], List[float]]

class BatchPredictRequest(BaseModel):
    items: List[SinglePredictRequest]

def parse_input_to_5d_vector(input_features: Union[Dict[str, Optional[float]], List[float]]) -> np.ndarray:
    """
    Parses any input format (5-element array, 5-domain dict, or 31-indicator dict) into a 5D vector.
    """
    vec_5d = np.zeros(5, dtype=np.float64)

    if isinstance(input_features, list):
        if len(input_features) == 5:
            for i in range(5):
                val = input_features[i]
                vec_5d[i] = 0.0 if (val is None or np.isnan(val)) else max(0.0, min(1.0, float(val)))
            return vec_5d
        elif len(input_features) == 31:
            # 31 items in list
            # indices: phys: 0..5, cog: 6..13, lang: 14..23, soc: 24..28, aes: 29..30
            phys = [input_features[i] for i in range(0, 6) if input_features[i] is not None]
            cog = [input_features[i] for i in range(6, 14) if input_features[i] is not None]
            lang = [input_features[i] for i in range(14, 24) if input_features[i] is not None]
            soc = [input_features[i] for i in range(24, 29) if input_features[i] is not None]
            aes = [input_features[i] for i in range(29, 31) if input_features[i] is not None]
            
            vec_5d[0] = float(np.mean(phys)) if len(phys) > 0 else 0.0
            vec_5d[1] = float(np.mean(cog)) if len(cog) > 0 else 0.0
            vec_5d[2] = float(np.mean(lang)) if len(lang) > 0 else 0.0
            vec_5d[3] = float(np.mean(soc)) if len(soc) > 0 else 0.0
            vec_5d[4] = float(np.mean(aes)) if len(aes) > 0 else 0.0
            return np.clip(vec_5d, 0.0, 1.0)
        else:
            # Pad or truncate to 5
            for i in range(min(5, len(input_features))):
                val = input_features[i]
                vec_5d[i] = 0.0 if (val is None or np.isnan(val)) else max(0.0, min(1.0, float(val)))
            return vec_5d

    if isinstance(input_features, dict):
        # Check if direct 5 domain keys exist
        aliases = {
            "TheChat": ["thechat", "thể chất", "the_chat", "phys", "physical", "gdmn-physical"],
            "NhanThuc": ["nhanthuc", "nhận thức", "nhan_thuc", "cog", "cognition", "gdmn-cognition"],
            "NgonNgu": ["ngonngu", "ngôn ngữ", "ngon_ngu", "lang", "language", "gdmn-language"],
            "TinhCamXaHoi": ["tinhcamxahoi", "tình cảm - xã hội", "tình cảm và quan hệ xã hội", "soc", "social", "gdmn-social-emotional"],
            "ThamMy": ["thammy", "thẩm mỹ", "thẩm mĩ", "tham_my", "aes", "aesthetic", "gdmn-aesthetic"]
        }

        # Check if the keys are 31 indicator names
        has_31 = any(k.startswith(('phys_', 'cog_', 'lang_', 'soc_', 'aes_')) for k in input_features.keys())
        if has_31:
            dom_buckets = {"TheChat": [], "NhanThuc": [], "NgonNgu": [], "TinhCamXaHoi": [], "ThamMy": []}
            for k, v in input_features.items():
                if v is None or v == "":
                    continue
                try:
                    val_flt = max(0.0, min(1.0, float(v)))
                except (ValueError, TypeError):
                    continue
                k_lower = k.lower()
                if k_lower.startswith("phys"):
                    dom_buckets["TheChat"].append(val_flt)
                elif k_lower.startswith("cog"):
                    dom_buckets["NhanThuc"].append(val_flt)
                elif k_lower.startswith("lang"):
                    dom_buckets["NgonNgu"].append(val_flt)
                elif k_lower.startswith("soc"):
                    dom_buckets["TinhCamXaHoi"].append(val_flt)
                elif k_lower.startswith("aes"):
                    dom_buckets["ThamMy"].append(val_flt)

            for idx, key in enumerate(DOMAIN_KEYS):
                vals = dom_buckets[key]
                vec_5d[idx] = float(np.mean(vals)) if len(vals) > 0 else 0.0
            return np.clip(vec_5d, 0.0, 1.0)

        # Match domain aliases
        lower_input = {k.strip().lower(): v for k, v in input_features.items() if v is not None}
        for idx, key in enumerate(DOMAIN_KEYS):
            found_val = None
            for alias in aliases[key]:
                if alias in lower_input:
                    try:
                        found_val = float(lower_input[alias])
                        break
                    except (ValueError, TypeError):
                        pass
            if found_val is not None:
                vec_5d[idx] = max(0.0, min(1.0, found_val))

        return vec_5d

    return vec_5d

def compute_fcm_inference(input_features: Union[Dict[str, Optional[float]], List[float]]) -> Dict[str, Any]:
    # 1. Parse into standard 5D vector
    vec_5d = parse_input_to_5d_vector(input_features)

    # 2. Compute Euclidean distance to all 4 cluster centers
    # CENTERS_MATRIX shape: (4, 5)
    diff = CENTERS_MATRIX - vec_5d
    distances = np.linalg.norm(diff, axis=1) # shape: (4,)

    # 3. Compute Fuzzy Membership Degrees
    # u_ij = 1 / sum_k (d_ij / d_kj) ^ (2 / (m - 1))
    power = 2.0 / (M_FUZZINESS - 1.0) # 2.0 / 0.2 = 10.0
    memberships = np.zeros(NUM_CLUSTERS, dtype=np.float64)

    zero_indices = np.where(distances < 1e-9)[0]
    if len(zero_indices) > 0:
        for z in zero_indices:
            memberships[z] = 1.0 / len(zero_indices)
    else:
        for i in range(NUM_CLUSTERS):
            ratio = distances[i] / distances
            memberships[i] = 1.0 / np.sum(np.power(ratio, power))

    # Normalize membership to sum exactly 1.0
    total_mem = np.sum(memberships)
    if total_mem > 0:
        memberships = memberships / total_mem

    standardized_memberships = [float(round(m, 4)) for m in memberships]

    # Best winning cluster: argmax of memberships
    best_cluster_id = int(np.argmax(standardized_memberships) + 1)
    cluster_meta = CLUSTER_INFO[best_cluster_id]

    radar_scores = {
        DOMAIN_DISPLAY[key]: float(round(vec_5d[i], 3))
        for i, key in enumerate(DOMAIN_KEYS)
    }

    features_5d = {
        key: float(round(vec_5d[i], 3))
        for i, key in enumerate(DOMAIN_KEYS)
    }

    return {
        "cluster_id": cluster_meta["id"],
        "cluster_name": cluster_meta["name"],
        "cluster_tag": cluster_meta["tag"],
        "memberships": standardized_memberships, # [u1, u2, u3, u4]
        "radar_scores": radar_scores,
        "features_5d": features_5d
    }

@app.get("/health")
def health_check():
    return {
        "status": "healthy",
        "service": "fcm-preschool-clusterer-5d",
        "clusters_loaded": NUM_CLUSTERS,
        "fuzziness_m": M_FUZZINESS,
        "dimensions": len(DOMAIN_KEYS),
        "domains": [DOMAIN_DISPLAY[k] for k in DOMAIN_KEYS]
    }

@app.get("/api/v1/fcm/indicators")
def get_indicators_list():
    return {
        "count": len(DOMAIN_KEYS),
        "dimensions": DOMAIN_KEYS,
        "domain_display": DOMAIN_DISPLAY,
        "codebook_indicators_count": len(DOMAINS_MAP)
    }

@app.get("/api/v1/fcm/clusters")
def get_clusters_list():
    return {
        "clusters": list(CLUSTER_INFO.values()),
        "centers": [
            {
                "id": i + 1,
                "name": cluster_names[i],
                "centers": {DOMAIN_DISPLAY[DOMAIN_KEYS[j]]: float(round(CENTERS_MATRIX[i, j], 3)) for j in range(5)}
            }
            for i in range(NUM_CLUSTERS)
        ]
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
