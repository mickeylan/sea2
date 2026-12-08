"""Publish independently verified local drink fragments; no originals."""
from pathlib import Path
import hashlib
root=Path('Assets/StreamingAssets/OriginalCity')
items=[('DrinkResources/drink-resources.bytes','john-drink-resources.bytes','72ce8343a2e2d92937eaecb89d3807a70d5c283bb0146751197b5dc02ca40340'),('DrinkDynamicPat/dynamic-pat.bytes','john-drink-dynamic-pat.bytes','5b1a36ebecb9a623974ab870cc392031792c7e47621c4968017a41796ed564a9'),('DrinkPurchasedGoods/goods-names.bytes','john-drink-goods-names.bytes','b8b955f054f8c14c70fed98855500e8e72d7dec65d5e8e0b4f7d9a85032b7f98')]
for local,name,sha in items:
    b=(Path('Builds/PortEntryEvidence')/local).read_bytes();assert hashlib.sha256(b).hexdigest()==sha
    out=root/name
    if out.exists():assert out.read_bytes()==b,'Do not overwrite an unreviewed bank'
    else:out.write_bytes(b)
    assert out.read_bytes()==b
print('PASS published3 local authenticated drink banks; all source hashes/readback equal; no original access')
