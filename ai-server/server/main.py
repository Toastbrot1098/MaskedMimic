import uvicorn
from . import config

if __name__ == "__main__":
    cfg = config.load()
    uvicorn.run("server.app:app", host=cfg["host"], port=int(cfg["port"]), log_level="warning")