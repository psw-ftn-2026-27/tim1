\timing off
set jit=off;
create temp table t as select gen_random_uuid() id, g n from generate_series(1,1000) g;
create temp table u as select gen_random_uuid() id, g n from generate_series(1,5000) g;
create temp table p as select gen_random_uuid() id, u.id buyer, 'Tour'::varchar(20) etype, t.id eid, now() at_ from generate_series(1,100000) g join u on u.n=1+(g*7919)%5000 join t on t.n=1+(g/5000*37+g)%1000;
analyze t; analyze u; analyze p;
select count(*) purchases, count(distinct buyer) buyers from p;
create temp table r(step text, ms numeric);
create function pg_temp.loop_() returns int language plpgsql as $$ declare x record; c int:=0; b uuid; begin select id into b from u where n=1; for x in select id from t loop if exists(select 1 from p where buyer=b and etype='Tour' and eid=x.id) then c:=c+1; end if; end loop; return c; end $$;
do $$ declare s timestamptz; c int; b uuid; begin select id into b from u where n=1;
s:=clock_timestamp(); c:=pg_temp.loop_(); insert into r values('1000 upita bez indeksa (kupljeno '||c||')',extract(epoch from clock_timestamp()-s)*1000);
s:=clock_timestamp(); perform eid from p where buyer=b and etype='Tour'; insert into r values('1 upit bez indeksa',extract(epoch from clock_timestamp()-s)*1000);
create index pidx on p(buyer,etype,eid); analyze p;
s:=clock_timestamp(); c:=pg_temp.loop_(); insert into r values('1000 upita sa indeksom',extract(epoch from clock_timestamp()-s)*1000);
s:=clock_timestamp(); perform eid from p where buyer=b and etype='Tour'; insert into r values('1 upit sa indeksom',extract(epoch from clock_timestamp()-s)*1000);
end $$;
select step, round(ms,2) ms from r;
create temp table b1 as select 1 id; create temp table c1 as select g id,1 bid, repeat('x',200) txt from generate_series(1,100) g; create temp table v1 as select g id,1 bid from generate_series(1,300) g;
select count(*) rows_returned, pg_size_pretty(sum(length(txt))::bigint) comment_text from b1 left join c1 on c1.bid=b1.id left join v1 on v1.bid=b1.id;
